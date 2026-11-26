# calendar-contacts-notifications Specification

## Purpose

این قابلیت تقویم شمسی (شامل مناسبت‌های سیستمی، ادمین، شخصی و تولد خودکار Mutual Followها)، مدیریت مخاطبین و اعلان‌های سیستم با پردازش پس‌زمینه Hangfire را فراهم می‌کند.

## Requirements

### Requirement: Calendar Combines System, Admin, User Events and Mutual Follow Birthdays
سیستم SHALL در خروجی تقویم کاربر احرازشده، مناسبت‌های سیستمی، مناسبت‌های ادمین، مناسبت‌های شخصی همان کاربر و تولد خودکار دنبال‌شدگان متقابل (Mutual Follow) را برگرداند.

#### Scenario: Mutual follow birthday appears automatically in calendar
- **WHEN** کاربر A و کاربر B یکدیگر را دنبال می‌کنند (Mutual Follow) و کاربر A درخواست `GET /api/v1/calendar/events` ارسال می‌کند
- **THEN** تولد کاربر B به صورت خودکار با تقویم جلالی (`jm`, `jd`, `repeat: "yearly"`) در لیست مناسبت‌ها برگردانده می‌شود

#### Scenario: Non-admin user cannot create admin calendar events
- **WHEN** کاربر عادی درخواست ایجاد مناسبت در مسیر ادمین ارسال می‌کند
- **THEN** سیستم درخواست را با کد `403 Forbidden` رد می‌کند

### Requirement: Owner-Scoped Contacts and Notifications Management
کاربر احرازشده MUST تنها به مخاطبین و اعلان‌های متعلق به خودش دسترسی داشته باشد.

#### Scenario: User cannot modify or delete another user's contact or notification
- **WHEN** کاربر تلاش می‌کند مخاطب یا اعلان متعلق به کاربر دیگر را ویرایش یا حذف کند
- **THEN** سیستم دسترسی را مسدود کرده و پاسخ `404 Not Found` یا `403 Forbidden` برمی‌گرداند

### Requirement: Daily Birthday Reminder Background Job
سیستم SHALL یک جاب زمان‌بندی‌شده روزانه در Hangfire برای تولید اعلان یادآوری تولد دوستان (Mutual Follow) بدون ایجاد اعلان تکراری در یک روز اجرا کند.

#### Scenario: Birthday reminder job creates notification once per day
- **WHEN** جاب یادآوری تولد در روزی که تولد یک Mutual Follow است اجرا می‌شود
- **THEN** یک اعلان از نوع `Event` برای کاربر ثبت می‌شود و اجرای مجدد جاب در همان روز اعلان تکراری ایجاد نمی‌کند
