using Chikado.Domain.Enums;

namespace Chikado.Domain.Entities;

public sealed class CalendarEvent
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid? OwnerUserId { get; set; }
    public required string Title { get; set; }
    public string? Subtitle { get; set; }
    public required string Icon { get; set; }
    public int? JalaliYear { get; set; }
    public int JalaliMonth { get; set; }
    public int JalaliDay { get; set; }
    public CalendarEventRepeat Repeat { get; set; } = CalendarEventRepeat.None;
    public int[] ExcludedYears { get; set; } = [];
    public CalendarEventSource Source { get; set; } = CalendarEventSource.User;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public User? OwnerUser { get; set; }
}
