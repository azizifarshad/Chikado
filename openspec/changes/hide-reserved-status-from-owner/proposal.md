# Proposal

## Why

در وضعیت فعلی، وقتی کاربر وارد پروفایل یا لیست کادوی خودش می‌شود، برچسب «رزرو شده» را روی کادوهای خود می‌بیند که می‌تواند سورپرایز هدیه‌گرفتن را از بین ببرد. صاحب پروفایل/لیست کادو نباید متوجه شود کدام‌یک از کادوهایش رزرو شده است، در حالی که سایر دنبال‌کنندگان و دوستان مجاز همچنان باید وضعیت رزروشدن را ببینند تا هدیه تکراری نخرند.

## What Changes

- پنهان‌سازی کامل وضعیت رزرو (`isReserved = false`, `reservedByMe = false`, `reservedBy = null`) در تمام پاسخ‌های API سرور برای صاحب پروفایل و لیست کادو (شامل `GET /api/v1/profile`، `GET /api/v1/users/{ownerId}`، `GET /api/v1/users/{ownerId}/wishlist` و `GET /api/v1/users/{ownerId}/wishlist/{itemId}` و خروجی‌های `Create`/`Update` آیتم).
- حفظ نمایش وضعیت `isReserved = true` (با `reservedBy = null`) برای بازدیدکنندگان غیرمالک مجاز، و حفظ `reservedByMe = true` صرفاً برای رزروکننده.
- حذف نمایش برچسب «رزرو شده» در نمای مالک در کامپوننت‌های رابط کاربری (`ProfileView.vue`، `WishlistListView.vue`، `WishlistItemView.vue`).
- به‌روزرسانی تست‌های یکپارچه (`WishlistIntegrationTests`) برای تضمین اینکه صاحب لیست کادو در هیچ اندپوینتی نشانه `isReserved = true` را دریافت نمی‌کند.

## Capabilities

### New Capabilities

<!-- قابلیت جدیدی اضافه نمی‌شود -->

### Modified Capabilities

- `wishlist-reservations`: تغییر الزام `Server-Side Reserver Identity Privacy` به‌گونه‌ای که علاوه بر هویت رزروکننده، خود وضعیت رزروشدن (`isReserved`) نیز در پاسخ‌های سرور و رابط کاربری برای صاحب لیست کادو پنهان باشد.

## Impact

- بک‌اند: `backend/src/Chikado.Infrastructure/Users/UserProfileService.cs`، `backend/src/Chikado.Infrastructure/Wishlists/WishlistService.cs`
- تست‌ها: `backend/tests/Chikado.IntegrationTests/WishlistIntegrationTests.cs`
- فرانت‌اند: `app/components/profile/ProfileView.vue`، `app/components/wishlist/WishlistListView.vue`، `app/components/wishlist/WishlistItemView.vue`
- مستندات OpenSpec: `openspec/specs/wishlist-reservations/spec.md` (پس از آرشیو)
