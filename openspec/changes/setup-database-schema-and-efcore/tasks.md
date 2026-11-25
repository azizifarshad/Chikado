# Tasks

## 1. Domain Entities & Enums

- [ ] 1.1 Create domain enums (`UserRole`, `CalendarEventRepeat`, `CalendarEventSource`, `NotificationType`, `ReservationStatus`) in `Chikado.Domain/Enums/` and verify `dotnet build backend/Chikado.sln` succeeds.
- [ ] 1.2 Create normalized domain entities (`User`, `UserFollow`, `RefreshToken`, `Wishlist`, `WishlistItem`, `GiftReservation`, `WishlistFavorite`, `Contact`, `CalendarEvent`, `Notification`) in `Chikado.Domain/Entities/` and add unit tests in `Chikado.UnitTests` verifying domain invariants.

## 2. EF Core DbContext & Configurations

- [ ] 2.1 Add `Npgsql.EntityFrameworkCore.PostgreSQL` and `Microsoft.EntityFrameworkCore.Design` packages to `Chikado.Infrastructure` / `Chikado.Api` and implement `ChikadoDbContext` with snake_case table/column naming and `IEntityTypeConfiguration<T>` classes including unique constraints (`Username`, `PhoneNumber`, `(FollowerId, FolloweeId)`, `WishlistItemId` on active reservations).
- [ ] 2.2 Register `ChikadoDbContext` in `Chikado.Infrastructure` DI and `Program.cs` using `ConnectionStrings:Postgres`, and verify `dotnet build backend/Chikado.sln` succeeds with 0 warnings.

## 3. Migrations, Seeding & Verification

- [ ] 3.1 Generate the initial EF Core migration (`InitialCreate`) and implement an idempotent system calendar seed (`SystemCalendarSeeder`) for permanent national events (e.g., Nowruz).
- [ ] 3.2 Add integration tests in `Chikado.IntegrationTests` verifying unique constraints (`Username`/`PhoneNumber` duplication, duplicate `UserFollow`, and concurrent single-item `GiftReservation` constraint) and verify `dotnet test backend/Chikado.sln` passes.
