# ADR-005: ذخیره‌سازی فایل روی دیسک محلی پشت اینترفیس انتزاعی

- **وضعیت:** تاییدشده (Accepted)
- **تاریخ:** 2026-11-25
- **ماژول‌های مرتبط:** `FileStorage`, `Wishlist`, `Profile`, `app/components/AddWishlistItemModal.vue`

## زمینه (Context)
در `AddWishlistItemModal.vue` تصاویر انتخاب‌شده صرفاً به صورت `blob:` URL موقت مرورگر تولید می‌شوند و روی سرور ذخیره نمی‌شوند.

## رویکرد انتخاب‌شده
تعریف اینترفیس انتزاعی `IFileStorageService` در لایه Application بک‌اند `.NET 10` و پیاده‌سازی `LocalDiskFileStorageService` در لایه Infrastructure برای ذخیره فایل‌ها روی دیسک محلی (متصل به Docker Volume) در فاز اول.

## مزایا و معایب
- **مزایا:** سادگی راه‌اندازی در فاز اول و امکان مهاجرت بدون تغییر کد دامنه به S3 / Object Storage در آینده.
- **معایب:** در زمان مقیاس‌پذیری افقی (چند Instance)، باید پیاده‌سازی S3 جایگزین شود.

## پیامدها (Consequences)
- اعتبارسنجی نوع فایل (MIME / Magic Bytes) و محدودیت حجم (حداکثر ۱۰ مگابایت) در سرور انجام می‌شود.
