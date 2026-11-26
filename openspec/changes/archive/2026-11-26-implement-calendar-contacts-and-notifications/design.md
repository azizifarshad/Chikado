# Design

## Context

بر اساس `ADR-004` و `ADR-006`، این تغییر ماژول‌های تقویم، مخاطبین، اعلان‌ها و زمان‌بند Hangfire را پیاده‌سازی می‌کند.

## Goals / Non-Goals

**Goals:**
- تبدیل `DateOnly BirthDate` به تاریخ جلالی با `System.Globalization.PersianCalendar` در بک‌اند.
- اعتبارسنجی دقیق ماه شمسی (`1..12`) و روز شمسی (`1..31`) هنگام ایجاد/ویرایش مناسبت.
- جداسازی مسیر ادمین (`/api/v1/admin/calendar/events`) با `[Authorize(Roles = "Admin")]`.
- پیکربندی Hangfire با `PostgreSqlStorage` در تولید/توسعه (و `InMemoryStorage` یا غیرفعال در محیط `Testing` در صورت نبود نیاز در تست‌های Integration، یا اجرای مستقیم متد `BirthdayReminderJob.RunAsync` در تست).

**Non-Goals:**
- حذف `server/api/` ماک (در Change 7 انجام می‌شود).
