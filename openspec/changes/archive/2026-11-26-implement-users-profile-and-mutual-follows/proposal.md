# Proposal

## Why

در حال حاضر پروفایل کاربر، جستجوی کاربران و دنبال کردن روی `DataStore` ماک با شناسه هاردکدشده `'me'` کار می‌کنند و لینک `/profile/edit` در `app/pages/index.vue` به صفحه ناموجود (404) می‌رود. همچنین هیچ سرویس آپلود فایل واقعی روی سرور وجود ندارد. بر اساس ADR-004 و ADR-005، باید ماژول پروفایل، جستجو، دنبال کردن متقابل (Mutual Follow) و سرویس ذخیره‌سازی فایل (`IFileStorageService`) پیاده‌سازی شوند.

## What Changes

- پیاده‌سازی سرویس `IFileStorageService` و `LocalDiskFileStorageService` برای ذخیره ایمن تصاویر (آواتار، کاور، و در ادامه تصاویر کادو) روی دیسک محلی (`/app/uploads`) با اعتبارسنجی نوع فایل و حجم (حداکثر ۱۰ مگابایت) و سرو استاتیک در مسیر `/uploads`.
- پیاده‌سازی `IUserProfileService` و اندپوینت‌های `/api/v1/profile` (`GET`, `PATCH`, `POST /avatar`, `POST /cover`) و `/api/v1/users` (`GET /{id}`, `GET /search`, `POST /{id}/follow`).
- محاسبه دقیق `isFollowing` و `isMutualFollow` (دنبال‌شدگان متقابل) در کوئری‌های پروفایل و فالو.
- ساخت صفحه `app/pages/profile/edit.vue` و اتصال `app/pages/index.vue`، `app/pages/users/[id]/index.vue` و `app/composables/useUsers.ts` به APIهای `.NET 10`.

## Capabilities

### New Capabilities

- `user-profiles`: مدیریت پروفایل شخصی، ویرایش اطلاعات و آواتار/کاور با ذخیره‌سازی فایل روی دیسک، جستجوی کاربران، دنبال کردن و تشخیص دنبال‌شدگان متقابل (Mutual Follow).

### Modified Capabilities

<!-- تغییری در specs قبلی ایجاد نمی‌شود -->

## Impact

- افزوده شدن سرویس‌های Storage و UserProfile در `Chikado.Application`، `Chikado.Infrastructure` و `Chikado.Api`.
- ایجاد `app/pages/profile/edit.vue` و به‌روزرسانی `app/composables/useUsers.ts`، `app/pages/index.vue` و `app/pages/users/[id]/index.vue`.
- مرتبط با `ADR-004` و `ADR-005`.
