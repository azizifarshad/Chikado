# Design

## Context

به عنوان گام اول اجرای `ADR-001` و `ADR-006`، پروژه نیاز به یک اسکلت استاندارد بک‌اند **.NET 10 Web API** در مسیر `backend/` و یک محیط یکپارچه **Docker Compose** دارد. فرانت‌اند فعلی Nuxt 4 در ریشه مخزن باقی می‌ماند تا کدهای فعلی دست‌نخورده بمانند.

## Goals / Non-Goals

**Goals:**
- ایجاد Solution استاندارد `.NET 10` در `backend/Chikado.sln` با ساختار Modular Monolith / Clean Architecture:
  - `backend/src/Chikado.Domain`
  - `backend/src/Chikado.Application`
  - `backend/src/Chikado.Infrastructure`
  - `backend/src/Chikado.Api`
  - `backend/tests/Chikado.UnitTests` و `backend/tests/Chikado.IntegrationTests`
- راه‌اندازی `docker-compose.yml` در ریشه مخزن شامل `postgres` (PostgreSQL 17)، `redis` (Redis 7)، `backend` و `frontend`.
- پیکربندی Serilog، Global Exception Handler (ProblemDetails) و `/health` (با `AspNetCore.HealthChecks.NpgSql` و `AspNetCore.HealthChecks.Redis`).
- ایجاد `.env.example` شامل متغیرهای استاندارد برای هر چهار سرویس.

**Non-Goals:**
- تعریف جداول دامنه و EF Core Migrations (در Change 2 انجام می‌شود).
- پیاده‌سازی ماژول‌های Auth، Wishlist، Calendar و اتصال فرانت‌اند (در Changeهای 3 تا 7 انجام می‌شود).
- جابه‌جایی پوشه‌های فعلی Nuxt 4 (`app/`, `server/`) از ریشه مخزن.

## Decisions

1. **ساختار Clean Architecture در یک Solution واحد (.NET 10):**
   - *دلیل:* حفظ مرزهای روشن بین Domain، Application، Infrastructure و Api بدون پیچیدگی توزیع‌شده Microservices.
2. **استفاده از `ProblemDetails` (RFC 9457) برای خطاهای API:**
   - *دلیل:* استانداردسازی فرمت خطاها در کل بک‌اند پیش از اضافه شدن اندپوینت‌های دامنه.
3. **پیکربندی محیطی با `.env.example`:**
   - *دلیل:* جلوگیری از هاردکد شدن Connection Stringها و اسرار در `appsettings.json` یا مخزن Git.

## Risks / Trade-offs

- **تفاوت نسخه SDK .NET 10 در محیط محلی توسعه‌دهنده** → با ارائه Multi-stage `Dockerfile` مبتنی بر تصویر رسمی `mcr.microsoft.com/dotnet/sdk:10.0` و `aspnet:10.0`، بیلد و اجرا در کانتینر بدون وابستگی به نسخه محلی تضمین می‌شود.
