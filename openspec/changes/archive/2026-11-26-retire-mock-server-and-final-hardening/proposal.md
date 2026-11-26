# Proposal

## Why

اکنون تمام دامنه‌های محصول (`auth`, `users/profile`, `wishlist`, `calendar`, `contacts`, `notifications`) در بک‌اند `.NET 10` پیاده‌سازی و به فرانت‌اند Nuxt 4 متصل شده‌اند. برای تکمیل مهاجرت و جلوگیری از استفاده تصادفی از داده‌های جعلی، باید لایه ماک `DataStore` (`server/utils/storage.ts` و اندپوینت‌های ماک `server/api/*`) حذف شود و هنگام راه‌اندازی بک‌اند، Migration و Seed اولیه دیتابیس به‌صورت خودکار و ایمن اجرا شوند.

## What Changes

- افزودن اجرای خودکار `MigrateAsync()` و `SystemCalendarSeeder.SeedAsync()` در startup بک‌اند `Chikado.Api/Program.cs` (خارج از محیط `Testing`).
- حذف `server/utils/storage.ts`، `server/data/*` و تمام اندپوینت‌های ماک `server/api/{auth,calendar,contacts,notifications,profile,users}`؛ نگهداری `server/api/about/index.get.ts` با داده ایستا.
- بیلد و تست کامل استک با `dotnet test` و `docker compose up -d --build --wait`.

## Capabilities

### New Capabilities

- `production-bootstrap`: اجرای خودکار و Idempotent Migrationهای EF Core و Seed اولیه تقویم در هنگام راه‌اندازی سرویس بک‌اند، همراه با حذف کامل شبیه‌ساز ماک `DataStore` از Nuxt.

### Modified Capabilities

<!-- تغییری در specs قبلی ایجاد نمی‌شود -->

## Impact

- به‌روزرسانی `backend/src/Chikado.Api/Program.cs`.
- حذف فایل‌های ماک در `server/`.
