using Chikado.Application.Calendar.Interfaces;
using Microsoft.Extensions.Logging;

namespace Chikado.Infrastructure.Jobs;

public sealed class CalendarOccasionSyncJob(
    ICalendarOccasionSyncService syncService,
    ILogger<CalendarOccasionSyncJob> logger)
{
    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await syncService.SyncCurrentAndNextYearAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Calendar occasion background sync failed; DB fallback events remain active.");
        }
    }
}
