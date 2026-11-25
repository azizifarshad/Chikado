using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Chikado.Infrastructure.Persistence.Seed;

public static class SystemCalendarSeeder
{
    public static async Task SeedAsync(ChikadoDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var permanentEvents = new[]
        {
            new CalendarEvent
            {
                Id = Guid.Parse("01930000-0000-7000-8000-000000000001"),
                Title = "عید نوروز",
                Subtitle = "آغاز سال نو خورشیدی",
                Icon = "🌸",
                JalaliMonth = 1,
                JalaliDay = 1,
                Repeat = CalendarEventRepeat.Yearly,
                Source = CalendarEventSource.System
            },
            new CalendarEvent
            {
                Id = Guid.Parse("01930000-0000-7000-8000-000000000002"),
                Title = "سیزده‌بدر (روز طبیعت)",
                Subtitle = "جشن پایانی نوروز",
                Icon = "🌿",
                JalaliMonth = 1,
                JalaliDay = 13,
                Repeat = CalendarEventRepeat.Yearly,
                Source = CalendarEventSource.System
            },
            new CalendarEvent
            {
                Id = Guid.Parse("01930000-0000-7000-8000-000000000003"),
                Title = "شب یلدا",
                Subtitle = "بلندترین شب سال",
                Icon = "🍉",
                JalaliMonth = 9,
                JalaliDay = 30,
                Repeat = CalendarEventRepeat.Yearly,
                Source = CalendarEventSource.System
            }
        };

        var existingIds = await dbContext.CalendarEvents
            .Where(e => e.Source == CalendarEventSource.System)
            .Select(e => e.Id)
            .ToHashSetAsync(cancellationToken);

        var toInsert = permanentEvents.Where(e => !existingIds.Contains(e.Id)).ToArray();
        if (toInsert.Length > 0)
        {
            dbContext.CalendarEvents.AddRange(toInsert);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
