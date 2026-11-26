# Proposal

## Why

در وضعیت فعلی ویش‌لیست و رزرو هدیه روی `DataStore` ماک کار می‌کنند، آپلود تصویر در `AddWishlistItemModal.vue` صرفاً یک `blob:` URL موقت مرورگر می‌سازد، ویرایش/حذف آیتم وجود ندارد و هویت رزروکننده در پاسخ API به صاحب لیست نیز ارسال می‌شود. بر اساس ADR-004 و ADR-005، باید ماژول کامل ویش‌لیست، آپلود واقعی تصویر کادو و رزرو تک‌نفره مخفیانه در بک‌اند `.NET 10` پیاده‌سازی و به فرانت‌اند متصل شود.

## What Changes

- پیاده‌سازی `IWishlistService` و اندپوینت‌های `/api/v1/users/{id}/wishlist*`، `/api/v1/wishlist/items/{itemId}`، `/api/v1/wishlist/upload-image` و `/api/v1/profile/reserved`.
- **فیلترینگ امنیتی سمت سرور:** در پاسخ به صاحب ویش‌لیست، فقط وضعیت `isReserved` ارسال شده و هویت رزروکننده (`reservedBy`) کاملاً پنهان می‌ماند.
- **رزرو تک‌نفره اتمیک:** جلوگیری از رزرو کادوی خود (`400`) و جلوگیری از رزرو هم‌زمان یک آیتم توسط دو نفر (`409 Conflict` با اتکا به Unique Constraint دیتابیس).
- **آپلود واقعی تصویر کادو:** جایگزینی `blob:` URL در `AddWishlistItemModal.vue` با آپلود به `/api/v1/wishlist/upload-image` (`IFileStorageService`).
- اتصال کامل صفحات ویش‌لیست شخصی، ویش‌لیست دیگران و لیست رزروها در Nuxt 4 به APIهای `.NET 10`.

## Capabilities

### New Capabilities

- `wishlist-reservations`: مدیریت کامل آیتم‌های ویش‌لیست (ایجاد، مشاهده، ویرایش، حذف، آپلود تصویر)، علاقه‌مندی‌ها و رزرو تک‌نفره هدیه با مخفی ماندن هویت رزروکننده از صاحب لیست.

### Modified Capabilities

<!-- تغییری در specs قبلی ایجاد نمی‌شود -->

## Impact

- افزوده شدن سرویس‌ها و اندپوینت‌های Wishlist در `Chikado.Application`، `Chikado.Infrastructure` و `Chikado.Api`.
- به‌روزرسانی `app/composables/useWishlist.ts`، `app/components/AddWishlistItemModal.vue` و صفحات `wishlist/` و `reserved.vue`.
- مرتبط با `ADR-004` و `ADR-005`.
