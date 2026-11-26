# Design

## Context

بر اساس `ADR-004` و `ADR-005`، این تغییر منطق ویش‌لیست، رزرو تک‌نفره و آپلود تصویر را روی `ChikadoDbContext` و `IFileStorageService` پیاده‌سازی می‌کند.

## Goals / Non-Goals

**Goals:**
- ایجاد خودکار رکورد `Wishlist` برای کاربر در اولین درخواست افزودن یا مشاهده ویش‌لیست (در صورتی که وجود نداشته باشد).
- تفکیک Projection خروجی بر اساس `isOwner`:
  - برای صاحب لیست: `isReserved: bool`, `reservedBy: null`, `reservedByMe: false`
  - برای سایر کاربران: `isReserved: bool`, `reservedByMe: bool`, `reservedBy` شامل اطلاعات رزروکننده
- اعتبارسنجی `shopUrl` (تنها `http://` و `https://` مجاز است) برای جلوگیری از تزریق لینک `javascript:`.

**Non-Goals:**
- ارسال اعلان هنگام رزرو (در Change 6 همراه با سرویس اعلان‌ها اضافه می‌شود).
