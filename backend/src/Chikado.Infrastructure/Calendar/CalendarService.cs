using System.Globalization;
using Chikado.Application.Calendar.Contracts;
using Chikado.Application.Calendar.Interfaces;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Chikado.Infrastructure.Calendar;

public sealed class CalendarService(ChikadoDbContext dbContext) : ICalendarService
{
    private static readonly PersianCalendar PersianCalendar = new();

    public async Task<IReadOnlyList<CalendarEventDto>> GetEventsForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var storedEvents = await dbContext.CalendarEvents
            .AsNoTracking()
            .Where(e => e.Source == CalendarEventSource.System
                || e.Source == CalendarEventSource.Admin
                || (e.Source == CalendarEventSource.User && e.OwnerUserId == userId))
            .OrderBy(e => e.JalaliMonth)
            .ThenBy(e => e.JalaliDay)
            .ToListAsync(cancellationToken);

        var result = storedEvents.Select(MapEvent).ToList();

        // Automatically include birthdays of mutual-follow friends (accepted on both sides)
        var followingIds = dbContext.UserFollows
            .Where(f => f.FollowerId == userId && f.Status == FollowStatus.Accepted)
            .Select(f => f.FolloweeId);

        var mutualFriends = await dbContext.UserFollows
            .AsNoTracking()
            .Where(f => f.FolloweeId == userId
                && f.Status == FollowStatus.Accepted
                && followingIds.Contains(f.FollowerId))
            .Select(f => new
            {
                f.Follower.Id,
                f.Follower.Name,
                f.Follower.Username,
                f.Follower.BirthDate
            })
            .ToListAsync(cancellationToken);

        foreach (var friend in mutualFriends)
        {
            var dt = friend.BirthDate.ToDateTime(TimeOnly.MinValue);
            var jm = PersianCalendar.GetMonth(dt);
            var jd = PersianCalendar.GetDayOfMonth(dt);

            result.Add(new CalendarEventDto(
                $"birthday_{friend.Id:N}",
                $"تولد {friend.Name}",
                $"@{friend.Username}",
                "🎂",
                null,
                jm,
                jd,
                "yearly",
                [],
                "system",
                "birthday"));
        }

        return result;
    }

    public Task<(bool Succeeded, int StatusCode, string Message, CalendarEventDto? Event)> CreateUserEventAsync(
        Guid userId,
        UpsertCalendarEventRequest request,
        CancellationToken cancellationToken = default) =>
        CreateEventInternalAsync(userId, CalendarEventSource.User, request, cancellationToken);

    public Task<(bool Succeeded, int StatusCode, string Message, CalendarEventDto? Event)> CreateAdminEventAsync(
        UpsertCalendarEventRequest request,
        CancellationToken cancellationToken = default) =>
        CreateEventInternalAsync(null, CalendarEventSource.Admin, request, cancellationToken);

    public async Task<(bool Succeeded, int StatusCode, string Message, CalendarEventDto? Event)> UpdateUserEventAsync(
        Guid userId,
        Guid eventId,
        UpsertCalendarEventRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ValidateJalaliDate(request.Jm, request.Jd) || string.IsNullOrWhiteSpace(request.Title))
        {
            return (false, 400, "Valid title and Jalali date (jm 1..12, jd 1..31) are required.", null);
        }

        var ev = await dbContext.CalendarEvents
            .FirstOrDefaultAsync(e => e.Id == eventId && e.OwnerUserId == userId && e.Source == CalendarEventSource.User, cancellationToken);
        if (ev is null)
        {
            return (false, 404, "Calendar event not found.", null);
        }

        ev.Title = request.Title.Trim();
        ev.Subtitle = string.IsNullOrWhiteSpace(request.Subtitle) ? null : request.Subtitle.Trim();
        ev.Icon = string.IsNullOrWhiteSpace(request.Icon) ? "🎉" : request.Icon.Trim();
        ev.JalaliYear = request.Jy;
        ev.JalaliMonth = request.Jm;
        ev.JalaliDay = request.Jd;
        ev.Repeat = ParseRepeat(request.Repeat);

        await dbContext.SaveChangesAsync(cancellationToken);
        return (true, 200, "Calendar event updated.", MapEvent(ev));
    }

    public async Task<(bool Succeeded, int StatusCode, string Message)> DeleteUserEventAsync(
        Guid userId,
        Guid eventId,
        int? excludedYear,
        CancellationToken cancellationToken = default)
    {
        var ev = await dbContext.CalendarEvents
            .FirstOrDefaultAsync(e => e.Id == eventId && e.OwnerUserId == userId && e.Source == CalendarEventSource.User, cancellationToken);
        if (ev is null)
        {
            return (false, 404, "Calendar event not found.");
        }

        if (excludedYear.HasValue && ev.Repeat == CalendarEventRepeat.Yearly)
        {
            if (!ev.ExcludedYears.Contains(excludedYear.Value))
            {
                ev.ExcludedYears = [.. ev.ExcludedYears, excludedYear.Value];
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            return (true, 200, "Year excluded from recurring event.");
        }

        dbContext.CalendarEvents.Remove(ev);
        await dbContext.SaveChangesAsync(cancellationToken);
        return (true, 200, "Calendar event deleted.");
    }

    private async Task<(bool Succeeded, int StatusCode, string Message, CalendarEventDto? Event)> CreateEventInternalAsync(
        Guid? ownerUserId,
        CalendarEventSource source,
        UpsertCalendarEventRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || !ValidateJalaliDate(request.Jm, request.Jd))
        {
            return (false, 400, "Valid title and Jalali date (jm 1..12, jd 1..31) are required.", null);
        }

        var ev = new CalendarEvent
        {
            OwnerUserId = ownerUserId,
            Title = request.Title.Trim(),
            Subtitle = string.IsNullOrWhiteSpace(request.Subtitle) ? null : request.Subtitle.Trim(),
            Icon = string.IsNullOrWhiteSpace(request.Icon) ? "🎉" : request.Icon.Trim(),
            JalaliYear = request.Jy,
            JalaliMonth = request.Jm,
            JalaliDay = request.Jd,
            Repeat = ParseRepeat(request.Repeat),
            Source = source
        };

        dbContext.CalendarEvents.Add(ev);
        await dbContext.SaveChangesAsync(cancellationToken);
        return (true, 201, "Calendar event created.", MapEvent(ev));
    }

    private static bool ValidateJalaliDate(int jm, int jd) => jm is >= 1 and <= 12 && jd is >= 1 and <= 31;

    private static CalendarEventRepeat ParseRepeat(string? repeat) =>
        string.Equals(repeat, "yearly", StringComparison.OrdinalIgnoreCase)
            ? CalendarEventRepeat.Yearly
            : CalendarEventRepeat.None;

    private static CalendarEventDto MapEvent(CalendarEvent ev) => new(
        ev.Id.ToString(),
        ev.Title,
        ev.Subtitle,
        ev.Icon,
        ev.JalaliYear,
        ev.JalaliMonth,
        ev.JalaliDay,
        ev.Repeat == CalendarEventRepeat.Yearly ? "yearly" : "none",
        ev.ExcludedYears,
        ev.Source switch
        {
            CalendarEventSource.User => "user",
            _ => "admin"
        },
        ev.Source == CalendarEventSource.User ? "personal" : "occasion");
}
