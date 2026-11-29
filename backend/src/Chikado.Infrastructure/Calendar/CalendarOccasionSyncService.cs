using System.Globalization;
using System.Text.Json;
using Chikado.Application.Calendar.Interfaces;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Chikado.Infrastructure.Calendar;

public sealed class CalendarOccasionSyncService(
    HttpClient httpClient,
    ChikadoDbContext dbContext,
    IConnectionMultiplexer redis,
    ILogger<CalendarOccasionSyncService> logger) : ICalendarOccasionSyncService
{
    private static readonly PersianCalendar PersianCalendar = new();
    private static readonly TimeSpan YearSyncTtl = TimeSpan.FromDays(30);

    public async Task SyncCurrentAndNextYearAsync(CancellationToken cancellationToken = default)
    {
        var currentJy = PersianCalendar.GetYear(DateTime.UtcNow);
        await SyncYearIfNeededAsync(currentJy, cancellationToken);
        await SyncYearIfNeededAsync(currentJy + 1, cancellationToken);
    }

    public async Task<int> SyncYearAsync(int jalaliYear, CancellationToken cancellationToken = default)
    {
        var matchedByRule = new Dictionary<string, (LunarOccasionRule Rule, int Jm, int Jd)>(StringComparer.Ordinal);
        var fetchedMonths = 0;

        for (var month = 1; month <= 12; month++)
        {
            try
            {
                using var response = await httpClient.GetAsync($"api/calender?year={jalaliYear}&month={month}&holiday=false", cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    continue;
                }

                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

                if (!doc.RootElement.TryGetProperty("status", out var statusEl)
                    || statusEl.ValueKind != JsonValueKind.True
                    || !doc.RootElement.TryGetProperty("result", out var resultEl)
                    || resultEl.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                fetchedMonths++;

                foreach (var dayProp in resultEl.EnumerateObject())
                {
                    var dayObj = dayProp.Value;
                    if (!dayObj.TryGetProperty("solar", out var solarEl)
                        || !solarEl.TryGetProperty("day", out var dayNumEl)
                        || !dayNumEl.TryGetInt32(out var jd))
                    {
                        continue;
                    }

                    if (!dayObj.TryGetProperty("event", out var eventsEl) || eventsEl.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    var dayDescriptions = eventsEl.EnumerateArray()
                        .Where(x => x.ValueKind == JsonValueKind.String)
                        .Select(x => x.GetString() ?? string.Empty)
                        .ToList();

                    if (dayDescriptions.Count == 0)
                    {
                        continue;
                    }

                    foreach (var rule in CuratedOccasionCatalog.LunarRules)
                    {
                        if (matchedByRule.ContainsKey(rule.Key))
                        {
                            continue;
                        }

                        var matched = dayDescriptions.Any(desc =>
                            rule.Keywords.Any(kw => desc.Contains(kw, StringComparison.Ordinal)));

                        if (matched)
                        {
                            matchedByRule[rule.Key] = (rule, month, jd);
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Failed to fetch pnldev calendar for {Year}/{Month}.", jalaliYear, month);
            }
        }

        if (matchedByRule.Count == 0)
        {
            return 0;
        }

        var desiredEvents = matchedByRule.Values
            .Select(x => CuratedOccasionCatalog.CreateLunarEvent(x.Rule, jalaliYear, x.Jm, x.Jd))
            .ToList();

        var desiredIds = desiredEvents.Select(e => e.Id).ToHashSet();
        var existingById = await dbContext.CalendarEvents
            .Where(e => e.Source == CalendarEventSource.System && desiredIds.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, cancellationToken);

        var changed = 0;
        foreach (var ev in desiredEvents)
        {
            if (existingById.TryGetValue(ev.Id, out var existing))
            {
                if (existing.JalaliMonth != ev.JalaliMonth || existing.JalaliDay != ev.JalaliDay)
                {
                    existing.JalaliMonth = ev.JalaliMonth;
                    existing.JalaliDay = ev.JalaliDay;
                    existing.Title = ev.Title;
                    existing.Subtitle = ev.Subtitle;
                    existing.Icon = ev.Icon;
                    changed++;
                }
            }
            else
            {
                dbContext.CalendarEvents.Add(ev);
                changed++;
            }
        }

        if (changed > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (fetchedMonths >= 10)
        {
            await MarkYearSyncedAsync(jalaliYear);
        }

        logger.LogInformation("Calendar occasion sync finished for {Year}: {Matched} rules matched across {Months} months ({Changed} DB updates).",
            jalaliYear, matchedByRule.Count, fetchedMonths, changed);

        return changed;
    }

    private async Task SyncYearIfNeededAsync(int jalaliYear, CancellationToken cancellationToken)
    {
        try
        {
            var redisDb = redis.GetDatabase();
            if (await redisDb.KeyExistsAsync(SyncCacheKey(jalaliYear)))
            {
                return;
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis unavailable while checking calendar sync marker for {Year}.", jalaliYear);
        }

        await SyncYearAsync(jalaliYear, cancellationToken);
    }

    private async Task MarkYearSyncedAsync(int jalaliYear)
    {
        try
        {
            var redisDb = redis.GetDatabase();
            await redisDb.StringSetAsync(SyncCacheKey(jalaliYear), "1", YearSyncTtl);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis unavailable while storing calendar sync marker for {Year}.", jalaliYear);
        }
    }

    private static string SyncCacheKey(int jalaliYear) => $"chikado:calendar:occasions-synced:{jalaliYear}";
}
