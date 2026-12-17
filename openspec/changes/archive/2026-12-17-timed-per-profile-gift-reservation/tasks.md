# Tasks

## 1. OpenSpec & Database Schema
- [x] 1.1 Validate OpenSpec change (`proposal.md`, delta `specs/`, `design.md`, `tasks.md`)
- [x] 1.2 Add `ReservationStatus.Expired` and extend `GiftReservation` and `Notification` entities and EF configurations
- [x] 1.3 Generate and inspect EF Core migration with backfills and `(OwnerId, ReserverId)` filtered unique index

## 2. Backend Application & Infrastructure
- [x] 2.1 Update `WishlistContracts`, `IWishlistService`, `WishlistService`, `UserProfileContracts`, `UserProfileService`, and `WishlistEndpoints` for `TargetDate` (`[todayTehran, todayTehran + 1y]`), date updates, privacy guarantees, and per-profile reservation enforcement
- [x] 2.2 Update `NotificationContracts`, `INotificationService`, `NotificationService`, and `CalendarContactsNotificationsEndpoints` for `Gift` mapping, interactive follow-up response endpoint, and owner `"yes"` gift deletion + orphan image cleanup
- [x] 2.3 Implement and register `ReservationFollowUpJob` in Hangfire (`*/5 * * * *`) with Tehran dispatch windows, catch-up, anonymous owner notifications, SSE, and Web Push

## 3. Frontend Types, Components & Pages
- [x] 3.1 Update `shared/types/*` and `app/utils/jalali.ts` with Tehran today, date comparison, and +1 year helpers
- [x] 3.2 Add `minDate` / `maxDate` bounds support to `JalaliDatePicker.vue` and `JalaliDateField.vue`
- [x] 3.3 Update `useWishlist.ts`, `WishlistItemView.vue`, `users/[id]/wishlist/[itemId].vue`, `profile/reserved.vue`, and `ProfileView.vue` for target date selection, editing, display, and clear error feedback
- [x] 3.4 Update `useNotifications.ts` and `app/pages/notifications/index.vue` for interactive Yes/No follow-up buttons and answered state UI

## 4. Verification
- [x] 4.1 Update existing integration tests and add unit/integration tests covering date bounds, date editing, per-profile single reservation across both wishlists, 2-day expiration job, owner anonymity, and Yes/No notification responses
- [x] 4.2 Run full solution integration tests on Testcontainers (`Chikado.IntegrationTests` 17/17 passed, `Chikado.UnitTests` 106/106 passed), strict OpenSpec validation, and Nuxt production build
