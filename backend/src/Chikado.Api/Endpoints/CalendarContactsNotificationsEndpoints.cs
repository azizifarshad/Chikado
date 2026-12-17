using System.Security.Claims;
using Chikado.Api.Auth;
using Chikado.Application.Calendar.Contracts;
using Chikado.Application.Calendar.Interfaces;
using Chikado.Application.Contacts.Contracts;
using Chikado.Application.Contacts.Interfaces;
using Chikado.Application.Notifications.Contracts;
using Chikado.Application.Notifications.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Chikado.Api.Endpoints;

public static class CalendarContactsNotificationsEndpoints
{
    public static IEndpointRouteBuilder MapCalendarContactsNotificationsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var calendarGroup = endpoints.MapGroup("/api/v1/calendar/events")
            .WithTags("Calendar")
            .RequireAuthorization();

        calendarGroup.MapGet("/", async (
            ClaimsPrincipal principal,
            ICalendarService calendarService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var events = await calendarService.GetEventsForUserAsync(userId, ct);
            return Results.Ok(events);
        });

        calendarGroup.MapPost("/", async (
            [FromBody] UpsertCalendarEventRequest request,
            ClaimsPrincipal principal,
            ICalendarService calendarService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, ev) = await calendarService.CreateUserEventAsync(userId, request, ct);
            return succeeded
                ? Results.Created($"/api/v1/calendar/events/{ev!.Id}", ev)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        });

        calendarGroup.MapPut("/{id:guid}", async (
            Guid id,
            [FromBody] UpsertCalendarEventRequest request,
            ClaimsPrincipal principal,
            ICalendarService calendarService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, ev) = await calendarService.UpdateUserEventAsync(userId, id, request, ct);
            return succeeded
                ? Results.Ok(ev)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        });

        calendarGroup.MapDelete("/{id:guid}", async (
            Guid id,
            [FromQuery] int? year,
            ClaimsPrincipal principal,
            ICalendarService calendarService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message) = await calendarService.DeleteUserEventAsync(userId, id, year, ct);
            return succeeded
                ? Results.Ok(new { success = true })
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        });

        endpoints.MapPost("/api/v1/admin/calendar/events", async (
            [FromBody] UpsertCalendarEventRequest request,
            ICalendarService calendarService,
            CancellationToken ct) =>
        {
            var (succeeded, statusCode, message, ev) = await calendarService.CreateAdminEventAsync(request, ct);
            return succeeded
                ? Results.Created($"/api/v1/calendar/events/{ev!.Id}", ev)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        }).WithTags("Admin").RequireAuthorization(AdminRoleRequirement.PolicyName);

        var contactsGroup = endpoints.MapGroup("/api/v1/contacts")
            .WithTags("Contacts")
            .RequireAuthorization();

        contactsGroup.MapGet("/", async (
            ClaimsPrincipal principal,
            IContactService contactService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await contactService.GetContactsAsync(userId, ct));
        });

        contactsGroup.MapPost("/", async (
            [FromBody] CreateContactRequest request,
            ClaimsPrincipal principal,
            IContactService contactService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, contact) = await contactService.AddContactAsync(userId, request.UserId, ct);
            return succeeded
                ? Results.Json(contact, statusCode: statusCode)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        });

        contactsGroup.MapPatch("/{id:guid}", async (
            Guid id,
            [FromBody] UpdateContactRequest request,
            ClaimsPrincipal principal,
            IContactService contactService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, contact) = await contactService.UpdateContactAsync(userId, id, request.Name, ct);
            return succeeded
                ? Results.Ok(contact)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        });

        contactsGroup.MapDelete("/{id:guid}", async (
            Guid id,
            ClaimsPrincipal principal,
            IContactService contactService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var deleted = await contactService.DeleteContactAsync(userId, id, ct);
            return deleted ? Results.Ok(new { success = true }) : Results.NotFound();
        });

        contactsGroup.MapPost("/match-phones", async (
            [FromBody] MatchPhonesRequest request,
            ClaimsPrincipal principal,
            IContactService contactService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await contactService.MatchPhonesAsync(userId, request.Entries ?? [], ct));
        });

        var notificationsGroup = endpoints.MapGroup("/api/v1/notifications")
            .WithTags("Notifications")
            .RequireAuthorization();

        notificationsGroup.MapGet("/", async (
            ClaimsPrincipal principal,
            INotificationService notificationService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await notificationService.GetNotificationsAsync(userId, ct));
        });

        notificationsGroup.MapPatch("/{id:guid}/read", async (
            Guid id,
            ClaimsPrincipal principal,
            INotificationService notificationService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var ok = await notificationService.MarkAsReadAsync(userId, id, ct);
            return ok ? Results.Ok(new { success = true }) : Results.NotFound();
        });

        notificationsGroup.MapPost("/{id:guid}/mute-reminder", async (
            Guid id,
            ClaimsPrincipal principal,
            INotificationService notificationService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var ok = await notificationService.MuteReminderAsync(userId, id, ct);
            return ok ? Results.Ok(new { success = true, isReminderMuted = true }) : Results.NotFound();
        });

        notificationsGroup.MapPost("/{id:guid}/reservation-response", async (
            Guid id,
            [FromBody] RespondReservationFollowUpRequest? request,
            ClaimsPrincipal principal,
            INotificationService notificationService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, notification) = await notificationService.RespondToReservationFollowUpAsync(
                userId,
                id,
                request?.Answer ?? string.Empty,
                ct);

            return succeeded
                ? Results.Ok(new { success = true, message, notification })
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        });

        notificationsGroup.MapPost("/mark-all-read", async (
            ClaimsPrincipal principal,
            INotificationService notificationService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            await notificationService.MarkAllAsReadAsync(userId, ct);
            return Results.Ok(new { success = true });
        });

        notificationsGroup.MapDelete("/{id:guid}", async (
            Guid id,
            ClaimsPrincipal principal,
            INotificationService notificationService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var ok = await notificationService.DeleteAsync(userId, id, ct);
            return ok ? Results.Ok(new { success = true }) : Results.NotFound();
        });

        notificationsGroup.MapDelete("/", async (
            ClaimsPrincipal principal,
            INotificationService notificationService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            await notificationService.ClearAllAsync(userId, ct);
            return Results.Ok(new { success = true });
        });

        return endpoints;
    }
}
