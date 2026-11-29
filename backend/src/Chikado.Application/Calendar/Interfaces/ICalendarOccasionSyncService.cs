namespace Chikado.Application.Calendar.Interfaces;

public interface ICalendarOccasionSyncService
{
    Task<int> SyncYearAsync(int jalaliYear, CancellationToken cancellationToken = default);
    Task SyncCurrentAndNextYearAsync(CancellationToken cancellationToken = default);
}
