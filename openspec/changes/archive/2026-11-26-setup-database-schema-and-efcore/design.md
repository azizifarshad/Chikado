# Design

## Context

بر اساس `ADR-002`، `ADR-003` و `ADR-004`، پس از استقرار اسکلت `.NET 10` و PostgreSQL در `setup-monorepo-and-dotnet-backend`، باید لایه مدل دامنه و EF Core (`Npgsql`) را طراحی و پیاده‌سازی کنیم.

## Goals / Non-Goals

**Goals:**
- طراحی مدل‌های نرمال‌سازی‌شده با `Guid` (UUIDv7 از `.NET 9/10` با `Guid.CreateVersion7()`) برای تمام جداول جهت حذف تداخل شناسه (`Date.now()` / `max+1`).
- جداول اصلی:
  - `users`: `Id`, `Username` (Unique), `PhoneNumber` (Unique), `Name`, `Bio`, `AvatarUrl`, `CoverUrl`, `PasswordHash`, `BirthDate` (`DateOnly`, اجباری), `Role` (`User`/`Admin`), `IsPhoneVerified`, `CreatedAt`, `UpdatedAt`.
  - `user_follows`: `FollowerId`, `FolloweeId`, `CreatedAt` با کلید/ایندکس یکتای `(FollowerId, FolloweeId)`.
  - `refresh_tokens`: `Id`, `UserId`, `TokenHash` (Unique), `ExpiresAt`, `RevokedAt`, `CreatedAt`.
  - `wishlists`: `Id`, `OwnerId` (Unique یا One-to-Many برای توسعه آتی), `Title`, `CreatedAt`.
  - `wishlist_items`: `Id`, `WishlistId`, `Title`, `Price` (`decimal(18,0)`), `Brand`, `ImageUrl`, `Size`, `ColorsJson`, `ShopUrl`, `CreatedAt`.
  - `gift_reservations`: `Id`, `WishlistItemId` (Unique Index روی رزرو فعال), `ReserverId`, `Status`, `CreatedAt`.
  - `wishlist_favorites`: `UserId`, `WishlistItemId`, `CreatedAt` با PK مرکب.
  - `contacts`: `Id`, `OwnerId`, `TargetUserId`, `DisplayName`, `CreatedAt` با Unique `(OwnerId, TargetUserId)`.
  - `calendar_events`: `Id`, `OwnerUserId` (nullable برای `System`/`Admin`), `Title`, `Subtitle`, `Icon`, `JalaliYear` (nullable), `JalaliMonth`, `JalaliDay`, `Repeat` (`Yearly`/`None`), `ExcludedYearsJson`, `Source` (`System`/`Admin`/`User`), `CreatedAt`.
  - `notifications`: `Id`, `RecipientUserId`, `Type`, `Title`, `Message`, `IsRead`, `ActorUserId`, `GiftItemId`, `TargetUrl`, `CreatedAt`.

**Non-Goals:**
- پیاده‌سازی کنترلرها، Auth JWT و اندپوینت‌های HTTP دامنه (در Changeهای 3 تا 6 انجام می‌شوند).

## Decisions

1. **استفاده از `Guid.CreateVersion7()` برای Primary Keyها:**
   - *دلیل:* UUIDv7 هم یکتایی سراسری دارد و هم از نظر ترتیب زمانی در B-Tree ایندکس PostgreSQL بهینه است.
2. **اجبار تک‌رزروی در سطح دیتابیس:**
   - *دلیل:* وجود Unique Index روی `gift_reservations.WishlistItemId` (برای ردیف‌های فعال) مانع Race Condition بین دو درخواست هم‌زمان می‌شود.
3. **ذخیره تاریخ تولد با `DateOnly`:**
   - *دلیل:* بدون وابستگی به Timezone ذخیره می‌شود و تبدیل آن به تقویم جلالی در لایه Application دقیق خواهد بود.

## Risks / Trade-offs

- **تغییر احتمالی فیلدها در زمان پیاده‌سازی Auth/Wishlist** → با استفاده از EF Core Migrations، تغییرات اسکیما به‌صورت افزایشی و قابل بازگشت مدیریت می‌شوند.
