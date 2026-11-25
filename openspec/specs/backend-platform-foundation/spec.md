# backend-platform-foundation Specification

## Purpose

این قابلیت زیرساخت پایه بک‌اند ASP.NET Core (.NET 10)، اندپوینت بررسی سلامت سرویس‌ها (PostgreSQL و Redis)، لاگینگ ساختاریافته و محیط اجرای کانتینری Docker Compose را برای پروژه Chikado فراهم می‌کند.

## Requirements

### Requirement: Backend Health Endpoint Reports Dependency Readiness
سرویس بک‌اند SHALL یک اندپوینت سلامت در مسیر `/health` ارائه دهد که وضعیت اتصال به پایگاه داده PostgreSQL و کش Redis را بررسی و گزارش کند.

#### Scenario: All backing services are reachable
- **WHEN** یک درخواست `GET /health` به سرویس بک‌اند ارسال می‌شود و PostgreSQL و Redis در دسترس هستند
- **THEN** سیستم پاسخ HTTP `200 OK` با وضعیت `Healthy` برمی‌گرداند

#### Scenario: A required dependency is unreachable
- **WHEN** یک درخواست `GET /health` به سرویس بک‌اند ارسال می‌شود در حالی که PostgreSQL یا Redis در دسترس نیست
- **THEN** سیستم پاسخ HTTP `503 Service Unavailable` با وضعیت `Unhealthy` برمی‌گرداند

### Requirement: Containerized Local Development Stack
ساختار استقرار محلی MUST تمام سرویس‌های اصلی شامل `frontend`، `backend`، `postgres` و `redis` را از طریق Docker Compose با پیکربندی محیطی استاندارد راه‌اندازی کند.

#### Scenario: Starting the full stack with Docker Compose
- **WHEN** توسعه‌دهنده با استفاده از فایل `.env` معتبر دستور `docker compose up` را اجرا می‌کند
- **THEN** سرویس‌های `postgres`، `redis`، `backend` و `frontend` در یک شبکه مشترک بالا می‌آیند و داده‌های PostgreSQL و فایل‌های آپلودی روی Volumeهای پایدار ذخیره می‌شوند

### Requirement: Structured Request and Error Logging
سرویس بک‌اند MUST لاگ‌های درخواست‌ها و خطاهای کنترل‌نشده را به صورت ساختاریافته (Structured Logging) ثبت کند و از ثبت اطلاعات حساس (مانند رمز عبور یا توکن‌ها) در لاگ جلوگیری نماید.

#### Scenario: Unhandled exception during API request
- **WHEN** در پردازش یک درخواست HTTP خطای کنترل‌نشده رخ می‌دهد
- **THEN** سیستم خطا را به صورت ساختاریافته ثبت می‌کند و پاسخ استاندارد بدون افشای Stack Trace یا جزئیات حساس به کلاینت برمی‌گرداند
