using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Chikado.Infrastructure.Jobs;

/// <summary>
/// Resolves Iran Standard Time dates and selects a deterministic random minute inside
/// the configured notification windows: 12:30-14:30, 18:00-19:00, and 20:00-21:00.
/// </summary>
public static class ReminderScheduleSelector
{
    public static readonly TimeZoneInfo TehranTimeZone = ResolveTehranTimeZone();

    // (StartMinuteInclusive, DurationMinutes)
    private static readonly (int StartMinute, int DurationMinutes)[] DispatchWindows =
    [
        (12 * 60 + 30, 120), // 12:30 .. 14:29
        (18 * 60, 60),       // 18:00 .. 18:59
        (20 * 60, 60)        // 20:00 .. 20:59
    ];

    public static DateTime ToTehranDateTime(DateTimeOffset utcTime) =>
        TimeZoneInfo.ConvertTime(utcTime, TehranTimeZone).DateTime;

    public static TimeOnly GetScheduledTehranTime(Guid recipientUserId, string dedupeKey)
    {
        var input = Encoding.UTF8.GetBytes($"{recipientUserId:N}:{dedupeKey}");
        var hash = SHA256.HashData(input);

        var windowRoll = BinaryPrimitives.ReadUInt32LittleEndian(hash.AsSpan(0, 4));
        var minuteRoll = BinaryPrimitives.ReadUInt32LittleEndian(hash.AsSpan(4, 4));

        var window = DispatchWindows[(int)(windowRoll % (uint)DispatchWindows.Length)];
        var minuteOffset = (int)(minuteRoll % (uint)window.DurationMinutes);
        var totalMinutes = window.StartMinute + minuteOffset;

        return new TimeOnly(totalMinutes / 60, totalMinutes % 60);
    }

    public static DateTimeOffset GetScheduledUtc(DateOnly tehranDate, Guid recipientUserId, string dedupeKey)
    {
        var tehranTime = GetScheduledTehranTime(recipientUserId, dedupeKey);
        var tehranLocal = tehranDate.ToDateTime(tehranTime, DateTimeKind.Unspecified);
        var utcDateTime = TimeZoneInfo.ConvertTimeToUtc(tehranLocal, TehranTimeZone);
        return new DateTimeOffset(utcDateTime, TimeSpan.Zero);
    }

    public static int ResolveEffectiveJalaliDay(PersianCalendar calendar, int jalaliYear, int jalaliMonth, int jalaliDay)
    {
        if (jalaliMonth == 12 && jalaliDay == 30 && !calendar.IsLeapYear(jalaliYear))
        {
            return 29;
        }
        return jalaliDay;
    }

    private static TimeZoneInfo ResolveTehranTimeZone()
    {
        foreach (var id in new[] { "Asia/Tehran", "Iran Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
                // Try next timezone ID.
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone(
            "Asia/Tehran",
            TimeSpan.FromMinutes(210),
            "Iran Standard Time",
            "Iran Standard Time");
    }
}
