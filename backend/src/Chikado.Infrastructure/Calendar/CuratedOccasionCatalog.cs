using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;

namespace Chikado.Infrastructure.Calendar;

public sealed record LunarOccasionRule(
    string Key,
    string Title,
    string Subtitle,
    string Icon,
    string[] Keywords);

public static class CuratedOccasionCatalog
{
    private static readonly PersianCalendar PersianCalendar = new();

    public static readonly IReadOnlyList<LunarOccasionRule> LunarRules =
    [
        new("mothers-day", "روز مادر و روز زن", "ولادت حضرت فاطمه زهرا (س)", "💐", ["روز مادر"]),
        new("fathers-day", "روز پدر و روز مرد", "ولادت امام علی (ع)", "👔", ["روز پدر"]),
        new("girls-day", "روز دختر", "ولادت حضرت معصومه (س)", "🎀", ["روز دختر"]),
        new("nurses-day", "روز پرستار", "ولادت حضرت زینب (س)", "🩺", ["روز پرستار"]),
        new("youth-day", "روز جوان", "ولادت حضرت علی اکبر (ع)", "🌟", ["روز جوان"]),
        new("eid-fitr", "عید سعید فطر", "جشن پایان ماه رمضان", "🌙", ["عید سعید فطر"]),
        new("eid-adha", "عید سعید قربان", "عید قربان", "🐑", ["عید سعید قربان"]),
        new("eid-ghadir", "عید سعید غدیر خم", "عید بزرگ غدیر", "✨", ["عید سعید غدیر"]),
        new("mabath", "عید مبعث", "مبعث پیامبر اکرم (ص)", "🕌", ["مبعث رسول اکرم", "عید مبعث"]),
        new("nimeh-shaban", "جشن نیمه شعبان", "ولادت حضرت مهدی (عج)", "🎉", ["نیمه شعبان"]),
    ];

    // Official Iranian fallback dates (verified against time.ir / pnldev) when external sync is offline.
    private static readonly IReadOnlyList<(int Jy, string Key, int Jm, int Jd)> BuiltInLunarFallbacks =
    [
        // 1404
        (1404, "eid-fitr", 1, 11),
        (1404, "girls-day", 2, 9),
        (1404, "eid-adha", 3, 16),
        (1404, "eid-ghadir", 3, 24),
        (1404, "nurses-day", 8, 5),
        (1404, "mothers-day", 9, 20),
        (1404, "fathers-day", 10, 13),
        (1404, "mabath", 10, 27),
        (1404, "youth-day", 11, 11),
        (1404, "nimeh-shaban", 11, 15),

        // 1405
        (1405, "girls-day", 1, 30),
        (1405, "eid-adha", 3, 7),
        (1405, "eid-ghadir", 3, 15),
        (1405, "nurses-day", 7, 25),
        (1405, "mothers-day", 9, 9),
        (1405, "fathers-day", 10, 2),
        (1405, "mabath", 10, 16),
        (1405, "youth-day", 10, 30),
        (1405, "nimeh-shaban", 11, 4),
        (1405, "eid-fitr", 12, 19),

        // 1406
        (1406, "eid-adha", 2, 27),
        (1406, "eid-ghadir", 3, 4),
        (1406, "nurses-day", 7, 14),
        (1406, "mothers-day", 8, 29),
        (1406, "fathers-day", 9, 21),
        (1406, "mabath", 10, 5),
        (1406, "youth-day", 10, 19),
        (1406, "nimeh-shaban", 10, 23),
        (1406, "eid-fitr", 12, 8),
    ];

    public static Guid DeterministicGuid(string key)
    {
        var bytes = MD5.HashData(Encoding.UTF8.GetBytes($"chikado-system-calendar:{key}"));
        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x40);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        return new Guid(bytes);
    }

    public static IReadOnlyList<CalendarEvent> BuildInitialSystemEvents(DateTimeOffset? nowUtc = null)
    {
        var referenceDate = (nowUtc ?? DateTimeOffset.UtcNow).UtcDateTime;
        var currentJy = PersianCalendar.GetYear(referenceDate);

        var events = new List<CalendarEvent>
        {
            // Fixed yearly Jalali occasions (preserving original 3 seed IDs)
            CreateFixedSolar(Guid.Parse("01930000-0000-7000-8000-000000000001"), "عید نوروز", "آغاز سال نو خورشیدی", "🌸", 1, 1),
            CreateFixedSolar(Guid.Parse("01930000-0000-7000-8000-000000000002"), "سیزده‌بدر (روز طبیعت)", "جشن پایانی نوروز", "🌿", 1, 13),
            CreateFixedSolar(Guid.Parse("01930000-0000-7000-8000-000000000003"), "شب یلدا", "بلندترین شب سال", "🍉", 9, 30),
            CreateFixedSolar(DeterministicGuid("solar:architecture-day"), "روز معماری", "بزرگداشت شیخ بهایی", "🏛️", 2, 3),
            CreateFixedSolar(DeterministicGuid("solar:teacher-day"), "روز معلم", "بزرگداشت مقام معلم", "👩‍🏫", 2, 12),
            CreateFixedSolar(DeterministicGuid("solar:photography-day"), "روز عکاسی", "روز جهانی عکاسی", "📷", 5, 28),
            CreateFixedSolar(DeterministicGuid("solar:doctor-day"), "روز پزشک", "زادروز ابوعلی سینا", "🩺", 6, 1),
            CreateFixedSolar(DeterministicGuid("solar:employee-day"), "روز کارمند", "گرامیداشت روز کارمند", "💼", 6, 4),
            CreateFixedSolar(DeterministicGuid("solar:pharmacist-day"), "روز داروساز", "زادروز زکریای رازی", "💊", 6, 5),
            CreateFixedSolar(DeterministicGuid("solar:child-day"), "روز کودک", "روز ملی کودک", "🧸", 7, 16),
            CreateFixedSolar(DeterministicGuid("solar:pupil-day"), "روز دانش‌آموز", "روز دانش‌آموز", "🎒", 8, 13),
            CreateFixedSolar(DeterministicGuid("solar:accountant-day"), "روز حسابدار", "روز حسابدار", "🧮", 9, 15),
            CreateFixedSolar(DeterministicGuid("solar:student-day"), "روز دانشجو", "روز دانشجو", "🎓", 9, 16),
            CreateFixedSolar(DeterministicGuid("solar:sepandarmazgan"), "سپندارمذگان", "جشن عشق ایرانی", "💝", 11, 29),
            CreateFixedSolar(DeterministicGuid("solar:engineer-day"), "روز مهندس", "بزرگداشت خواجه نصیرالدین طوسی", "🛠️", 12, 5),
            CreateFixedSolar(DeterministicGuid("solar:lawyer-day"), "روز وکیل", "روز وکیل مدافع", "⚖️", 12, 7),
        };

        // Dynamic Jalali-mapped Gregorian holidays and Chaharshanbe Suri for [currentJy - 1 .. currentJy + 2]
        for (var jy = currentJy - 1; jy <= currentJy + 2; jy++)
        {
            events.AddRange(BuildDynamicYearEvents(jy));
        }

        // Built-in lunar fallback occasions so DB is populated immediately even without network
        var lunarByKey = LunarRules.ToDictionary(r => r.Key);
        foreach (var (jy, key, jm, jd) in BuiltInLunarFallbacks)
        {
            if (lunarByKey.TryGetValue(key, out var rule))
            {
                events.Add(CreateLunarEvent(rule, jy, jm, jd));
            }
        }

        return events;
    }

    public static CalendarEvent CreateLunarEvent(LunarOccasionRule rule, int jy, int jm, int jd) => new()
    {
        Id = DeterministicGuid($"lunar:{rule.Key}:{jy}"),
        Title = rule.Title,
        Subtitle = rule.Subtitle,
        Icon = rule.Icon,
        JalaliYear = jy,
        JalaliMonth = jm,
        JalaliDay = jd,
        Repeat = CalendarEventRepeat.None,
        Source = CalendarEventSource.System
    };

    private static CalendarEvent CreateFixedSolar(Guid id, string title, string subtitle, string icon, int jm, int jd) => new()
    {
        Id = id,
        Title = title,
        Subtitle = subtitle,
        Icon = icon,
        JalaliMonth = jm,
        JalaliDay = jd,
        Repeat = CalendarEventRepeat.Yearly,
        Source = CalendarEventSource.System
    };

    private static IEnumerable<CalendarEvent> BuildDynamicYearEvents(int jy)
    {
        var jan1Start = PersianCalendar.ToDateTime(jy, 1, 1, 0, 0, 0, 0);
        var yearDays = PersianCalendar.IsLeapYear(jy) ? 366 : 365;
        var endDate = jan1Start.AddDays(yearDays - 1);

        var startGy = jan1Start.Year;
        var endGy = endDate.Year;

        for (var gy = startGy; gy <= endGy; gy++)
        {
            var gregorianOccasions = new (string Key, string Title, string Subtitle, string Icon, DateTime Date)[]
            {
                ("new-year-gregorian", "سال نو میلادی", $"آغاز سال {gy} میلادی", "🎊", new DateTime(gy, 1, 1)),
                ("valentine", "روز ولنتاین", "روز عشق (۱۴ فوریه)", "💘", new DateTime(gy, 2, 14)),
                ("intl-womens-day", "روز جهانی زن", "۸ مارس میلادی", "🌷", new DateTime(gy, 3, 8)),
                ("programmers-day", "روز برنامه‌نویس", "۲۵۶مین روز سال میلادی", "👨‍💻", new DateTime(gy, 1, 1).AddDays(255)),
                ("intl-girls-day", "روز جهانی دختر", "۱۱ اکتبر میلادی", "👧", new DateTime(gy, 10, 11)),
                ("intl-mens-day", "روز جهانی مرد", "۱۹ نوامبر میلادی", "👨", new DateTime(gy, 11, 19)),
            };

            foreach (var occ in gregorianOccasions)
            {
                if (PersianCalendar.GetYear(occ.Date) != jy)
                {
                    continue;
                }

                yield return new CalendarEvent
                {
                    Id = DeterministicGuid($"gregorian:{occ.Key}:{jy}"),
                    Title = occ.Title,
                    Subtitle = occ.Subtitle,
                    Icon = occ.Icon,
                    JalaliYear = jy,
                    JalaliMonth = PersianCalendar.GetMonth(occ.Date),
                    JalaliDay = PersianCalendar.GetDayOfMonth(occ.Date),
                    Repeat = CalendarEventRepeat.None,
                    Source = CalendarEventSource.System
                };
            }
        }

        // Chaharshanbe Suri: Tuesday before the last Wednesday of Esfand
        var esfandLength = PersianCalendar.GetDaysInMonth(jy, 12);
        for (var jd = esfandLength; jd >= 1; jd--)
        {
            var dt = PersianCalendar.ToDateTime(jy, 12, jd, 0, 0, 0, 0);
            if (dt.DayOfWeek == DayOfWeek.Tuesday)
            {
                yield return new CalendarEvent
                {
                    Id = DeterministicGuid($"solar:chaharshanbe-suri:{jy}"),
                    Title = "چهارشنبه‌سوری",
                    Subtitle = "جشن شب چهارشنبه آخر سال",
                    Icon = "🔥",
                    JalaliYear = jy,
                    JalaliMonth = 12,
                    JalaliDay = jd,
                    Repeat = CalendarEventRepeat.None,
                    Source = CalendarEventSource.System
                };
                break;
            }
        }
    }
}
