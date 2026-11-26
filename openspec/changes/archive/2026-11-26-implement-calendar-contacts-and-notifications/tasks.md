# Tasks

## 1. Calendar, Contacts & Notifications Backend

- [x] 1.1 Implement `ICalendarService` (`CalendarService`) in `Chikado.Application` / `Chikado.Infrastructure` returning System, Admin, User events, and automatic Jalali birthdays for Mutual Follows, plus admin-only event creation.
- [x] 1.2 Implement `IContactService` (`ContactService`) and `INotificationService` (`NotificationService`) scoped strictly to `OwnerId` / `RecipientUserId`.
- [x] 1.3 Add `Hangfire.AspNetCore` and `Hangfire.PostgreSql`, configure Hangfire with PostgreSQL storage and recurring `BirthdayReminderJob`, and expose `/api/v1/calendar/events*`, `/api/v1/admin/calendar/events*`, `/api/v1/contacts*`, and `/api/v1/notifications*` endpoints.

## 2. Integration Tests

- [x] 2.1 Add integration tests in `Chikado.IntegrationTests/CalendarContactsNotificationsTests.cs` verifying: Mutual Follow automatic birthday in calendar, admin role `403` enforcement, owner-scoped contacts & notifications, and idempotent `BirthdayReminderJob` execution, and verify `dotnet test backend/Chikado.sln` passes.

## 3. Nuxt 4 Integration

- [x] 3.1 Update `app/pages/calendar.vue`, `app/composables/useContacts.ts`, `app/pages/contacts/index.vue`, `app/composables/useNotifications.ts`, and `app/pages/notifications/index.vue` to use `/api/v1/*` with `credentials: 'include'`.
- [x] 3.2 Run `dotnet test backend/Chikado.sln` and verify `npm run build` succeeds cleanly.
