using System.Globalization;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Calendar;
using Xunit;

namespace Chikado.UnitTests;

public sealed class CuratedOccasionCatalogTests
{
    private static readonly PersianCalendar PersianCalendar = new();

    [Fact]
    public void BuildInitialSystemEvents_ContainsUniqueIdsAndCoreOccasions()
    {
        var events = CuratedOccasionCatalog.BuildInitialSystemEvents(new DateTimeOffset(2026, 6, 15, 0, 0, 0, TimeSpan.Zero));

        Assert.Equal(events.Count, events.Select(e => e.Id).Distinct().Count());
        Assert.All(events, e => Assert.Equal(CalendarEventSource.System, e.Source));

        Assert.Contains(events, e => e.Title == "عید نوروز" && e.JalaliMonth == 1 && e.JalaliDay == 1 && e.Repeat == CalendarEventRepeat.Yearly);
        Assert.Contains(events, e => e.Title == "روز پزشک" && e.JalaliMonth == 6 && e.JalaliDay == 1 && e.Repeat == CalendarEventRepeat.Yearly);
        Assert.Contains(events, e => e.Title == "روز مهندس" && e.JalaliMonth == 12 && e.JalaliDay == 5 && e.Repeat == CalendarEventRepeat.Yearly);
        Assert.Contains(events, e => e.Title == "روز ولنتاین" && e.JalaliYear == 1405);
        Assert.Contains(events, e => e.Title == "روز برنامه‌نویس" && e.JalaliYear == 1405);
        Assert.Contains(events, e => e.Title == "روز مادر و روز زن" && e.JalaliYear == 1405 && e.JalaliMonth == 9 && e.JalaliDay == 9);
        Assert.Contains(events, e => e.Title == "روز پدر و روز مرد" && e.JalaliYear == 1405 && e.JalaliMonth == 10 && e.JalaliDay == 2);
        Assert.Contains(events, e => e.Title == "روز دختر" && e.JalaliYear == 1405 && e.JalaliMonth == 1 && e.JalaliDay == 30);

        // Chaharshanbe Suri must always land on a Tuesday in Esfand
        foreach (var cs in events.Where(e => e.Title == "چهارشنبه‌سوری"))
        {
            Assert.NotNull(cs.JalaliYear);
            Assert.Equal(12, cs.JalaliMonth);
            var dt = PersianCalendar.ToDateTime(cs.JalaliYear.Value, cs.JalaliMonth, cs.JalaliDay, 0, 0, 0, 0);
            Assert.Equal(DayOfWeek.Tuesday, dt.DayOfWeek);
        }
    }
}
