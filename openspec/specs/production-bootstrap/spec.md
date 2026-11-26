# production-bootstrap Specification

## Purpose

این قابلیت اجرای خودکار Migrationها و Seed اولیه پایگاه داده را هنگام راه‌اندازی بک‌اند تضمین کرده و لایه ماک درون‌حافظه‌ای Nuxt را بازنشسته می‌کند.

## Requirements

### Requirement: Idempotent Startup Database Migration and Seed
سرویس بک‌اند SHALL هنگام راه‌اندازی در محیط‌های اجرایی (غیر از `Testing`)، Migrationهای در انتظار EF Core و Seed مناسبت‌های دائمی سیستم را به‌صورت خودکار و Idempotent اجرا کند.

#### Scenario: Starting backend against an empty PostgreSQL database
- **WHEN** کانتینر `backend` روی یک دیتابیس PostgreSQL جدید بالا می‌آید
- **THEN** تمام جداول با Migration ساخته شده، مناسبت‌های دائمی سیستم Seed می‌شوند و اندپوینت `/health` وضعیت `Healthy` برمی‌گرداند

### Requirement: Retirement of In-Memory Mock Server Endpoints
فرانت‌اند Nuxt 4 MUST فاقد شبیه‌ساز `DataStore` درون‌حافظه‌ای و اندپوینت‌های ماک `server/api/` باشد.

#### Scenario: Production build succeeds without mock storage
- **WHEN** بیلد تولیدی Nuxt 4 در `Dockerfile` اجرا می‌شود
- **THEN** بیلد بدون هیچ‌گونه وابستگی به `server/utils/storage.ts` با موفقیت کامل انجام می‌شود
