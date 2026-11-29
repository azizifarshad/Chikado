namespace Chikado.Application.Calendar.Contracts;

public sealed record CalendarEventDto(
    string Id,
    string Title,
    string? Subtitle,
    string Icon,
    int? Jy,
    int Jm,
    int Jd,
    string Repeat,
    int[] ExcludedYears,
    string Source,
    string Category = "occasion");

public sealed record UpsertCalendarEventRequest(
    string Title,
    string? Subtitle,
    string Icon,
    int? Jy,
    int Jm,
    int Jd,
    string Repeat);
