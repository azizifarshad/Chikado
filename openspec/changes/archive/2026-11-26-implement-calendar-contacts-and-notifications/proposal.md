# Proposal

## Why

در حال حاضر تقویم مناسبت‌ها، مخاطبین و اعلان‌ها به `DataStore` ماک متصل هستند، تولد دوستان (Mutual Follow) به‌صورت خودکار در تقویم نمایش داده نمی‌شود، مناسبت‌های ادمین کنترل دسترسی ندارند و هیچ جاب پس‌زمینه‌ای برای یادآوری مناسبت‌ها/تولدها وجود ندارد. بر اساس ADR-004 و ADR-006، باید این سه ماژول همراه با Hangfire در `.NET 10` پیاده‌سازی و به فرانت‌اند متصل شوند.

## What Changes

- پیاده‌سازی `ICalendarService` با پشتیبانی از ۴ منبع:
  1. مناسبت‌های دائمی سیستم (`System`)
  2. مناسبت‌های تعریف‌شده توسط ادمین (`Admin` — با `[Authorize(Roles = "Admin")]`)
  3. مناسبت‌های شخصی کاربر (`User` — ایجاد، ویرایش، حذف، استثنای سالانه `excludedYears`)
  4. **تولد خودکار دوستان:** محاسبه و نمایش خودکار تولد کاربران **Mutual Follow** با تبدیل `BirthDate` به تاریخ جلالی (`PersianCalendar`).
- پیاده‌سازی `IContactService` و اندپوینت‌های `/api/v1/contacts/*` محدود به مالک (`OwnerId`).
- پیاده‌سازی `INotificationService` و اندپوینت‌های `/api/v1/notifications/*` محدود به گیرنده (`RecipientUserId`).
- راه‌اندازی **Hangfire** روی PostgreSQL و پیاده‌سازی جاب روزانه `BirthdayReminderJob` برای ایجاد اعلان یادآوری تولد دوستان.
- اتصال `app/pages/calendar.vue`، `app/composables/useContacts.ts` و `app/composables/useNotifications.ts` به APIهای `.NET 10`.

## Capabilities

### New Capabilities

- `calendar-contacts-notifications`: تقویم شمسی با ۴ منبع (سیستمی، ادمین، شخصی و تولد خودکار Mutual Followها)، مدیریت مخاطبین و مرکز اعلان‌ها همراه با جاب زمان‌بندی‌شده Hangfire.

### Modified Capabilities

<!-- تغییری در specs قبلی ایجاد نمی‌شود -->

## Impact

- افزوده شدن `Hangfire.AspNetCore` و `Hangfire.PostgreSql`.
- افزوده شدن سرویس‌ها و اندپوینت‌های Calendar، Contacts، Notifications و Jobs در `Chikado.*`.
- به‌روزرسانی `app/pages/calendar.vue`، `app/composables/useContacts.ts` و `app/composables/useNotifications.ts`.
- مرتبط با `ADR-004` و `ADR-006`.
