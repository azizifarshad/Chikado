# Proposal

## Why

اسکلت `.NET 10` و سرویس PostgreSQL در Change قبلی آماده شده‌اند، اما هنوز هیچ جدول، مدل دامنه، DbContext یا Migrationای برای ذخیره‌سازی پایدار داده‌های Chikado وجود ندارد. بر اساس ADR-002، ADR-003 و ADR-004، باید مدل‌های دامنه و اسکیمای نرمال‌سازی‌شده PostgreSQL با Entity Framework Core (`Npgsql`) طراحی و پیاده‌سازی شوند.

## What Changes

- تعریف موجودیت‌های دامنه (Domain Entities) در `Chikado.Domain` برای کل دامنه‌های محصول:
  - `User`, `UserFollow`, `RefreshToken` (با فیلدهای اجباری `Username`, `PhoneNumber`, `PasswordHash`, `BirthDate`, `Role`, `IsPhoneVerified`)
  - `Wishlist`, `WishlistItem`, `GiftReservation`, `WishlistFavorite`
  - `Contact`, `CalendarEvent`, `Notification`
- پیکربندی `ChikadoDbContext` با `Npgsql.EntityFrameworkCore.PostgreSQL`، Entity Type Configurations، ایندکس‌ها و Unique Constraints (از جمله تک‌رزروی بودن هر آیتم ویش‌لیست و یکتا بودن `Username`/`PhoneNumber`).
- ایجاد Migration اولیه EF Core و مکانیزم Seed داده‌های پایه (از جمله مناسبت‌های دائمی سیستم مانند عید نوروز).
- پیکربندی اجرای خودکار یا اسکریپتی Migration و تست یکپارچگی اتصال و Constraintهای دیتابیس.

## Capabilities

### New Capabilities

- `database-schema`: مدل‌سازی رابطه‌ای داده‌های Chikado در PostgreSQL با EF Core، شامل تمام جداول اصلی، روابط، ایندکس‌ها، قیدهای یکتایی (Unique Constraints) و داده‌های اولیه سیستم.

### Modified Capabilities

<!-- تغییری در مشخصات backend-platform-foundation ایجاد نمی‌شود -->

## Impact

- افزوده شدن Entities در `backend/src/Chikado.Domain/Entities/` و Enums در `backend/src/Chikado.Domain/Enums/`.
- افزوده شدن `ChikadoDbContext`، Configurations و Migrations در `backend/src/Chikado.Infrastructure/Persistence/`.
- افزوده شدن پکیج `Npgsql.EntityFrameworkCore.PostgreSQL` و `Microsoft.EntityFrameworkCore.Design` به `Infrastructure`/`Api`.
- بدون تغییر مخرب در فرانت‌اند Nuxt 4 فعلی.
