using Chikado.Domain.Enums;
using Chikado.Infrastructure.Calendar;
using Microsoft.EntityFrameworkCore;

namespace Chikado.Infrastructure.Persistence.Seed;

public static class SystemCalendarSeeder
{
    public static async Task SeedAsync(ChikadoDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var curatedEvents = CuratedOccasionCatalog.BuildInitialSystemEvents();

        var existingIds = await dbContext.CalendarEvents
            .Where(e => e.Source == CalendarEventSource.System)
            .Select(e => e.Id)
            .ToHashSetAsync(cancellationToken);

        var toInsert = curatedEvents.Where(e => !existingIds.Contains(e.Id)).ToArray();
        if (toInsert.Length > 0)
        {
            dbContext.CalendarEvents.AddRange(toInsert);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
