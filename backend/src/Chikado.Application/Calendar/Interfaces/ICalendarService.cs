using Chikado.Application.Calendar.Contracts;

namespace Chikado.Application.Calendar.Interfaces;

public interface ICalendarService
{
    Task<IReadOnlyList<CalendarEventDto>> GetEventsForUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, CalendarEventDto? Event)> CreateUserEventAsync(
        Guid userId,
        UpsertCalendarEventRequest request,
        CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, CalendarEventDto? Event)> CreateAdminEventAsync(
        UpsertCalendarEventRequest request,
        CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, CalendarEventDto? Event)> UpdateUserEventAsync(
        Guid userId,
        Guid eventId,
        UpsertCalendarEventRequest request,
        CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message)> DeleteUserEventAsync(
        Guid userId,
        Guid eventId,
        int? excludedYear,
        CancellationToken cancellationToken = default);
}
