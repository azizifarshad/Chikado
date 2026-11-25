# Proposal

## Why

پروژه Chikado در حال حاضر فاقد بک‌اند واقعی، پایگاه داده و زیرساخت استقرار است و تمام داده‌ها در حافظه موقت `DataStore` نگهداری می‌شوند. بر اساس ADR-001 و ADR-006، برای تبدیل پروژه به یک محصول تولیدی پایدار، باید اسکلت بک‌اند **ASP.NET Core Web API (.NET 10)** با معماری Modular Monolith و زیرساخت کانتینری **Docker Compose** (شامل PostgreSQL و Redis) در قالب Monorepo ایجاد شود.

## What Changes

- ایجاد ساختار بک‌اند **.NET 10 Web API** در مسیر `backend/` با معماری لایه‌بندی‌شده (`Domain`, `Application`, `Infrastructure`, `Api`).
- راه‌اندازی `docker-compose.yml` برای اجرای هم‌زمان سرویس‌های `frontend` (Nuxt 4)، `backend` (.NET 10)، `postgres` (PostgreSQL) و `redis` (Redis).
- پیکربندی **Serilog** برای Structured Logging در بک‌اند و تعریف اندپوینت سلامت (`/health`) برای بررسی وضعیت اتصال به PostgreSQL و Redis.
- ایجاد فایل `.env.example` برای مستندسازی متغیرهای محیطی مورد نیاز بدون قرار دادن اطلاعات حساس در Git.
- حفظ فرانت‌اند فعلی Nuxt 4 در ریشه مخزن در این فاز تا در تغییرات بعدی به‌صورت تدریجی به APIهای `.NET 10` متصل شود.

## Capabilities

### New Capabilities

- `backend-platform-foundation`: اسکلت اجرایی سرویس ASP.NET Core (.NET 10)، Healthcheckهای PostgreSQL/Redis، لاگینگ ساختاریافته با Serilog و محیط توسعه کانتینری با Docker Compose.

### Modified Capabilities

<!-- در حال حاضر هیچ Specification قبلی در openspec/specs/ وجود ندارد -->

## Impact

- افزوده شدن پوشه `backend/` (سرویس .NET 10)، `docker-compose.yml`، `Dockerfile` و `.env.example`.
- بدون تغییر مخرب (Breaking Change) در کدهای فعلی فرانت‌اند Nuxt 4 (`app/` و `server/`).
- مرتبط با `ADR-001`، `ADR-002` و `ADR-006`.
