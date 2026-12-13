# production-bootstrap Specification

## Purpose

این قابلیت اجرای خودکار Migrationها و Seed اولیه پایگاه داده را هنگام راه‌اندازی بک‌اند تضمین کرده و لایه ماک درون‌حافظه‌ای Nuxt را بازنشسته می‌کند.

## Requirements

### Requirement: Idempotent Startup Database Migration and Seed
سرویس بک‌اند SHALL هنگام راه‌اندازی در محیط‌های اجرایی (غیر از `Testing`)، Migrationهای در انتظار EF Core، Seed مناسبت‌های دائمی سیستم (`SystemCalendarSeeder`)، ارتقای مدیران اصلی سیستم (`SystemAdminSeeder`) و زمان‌بندی جاب‌های Hangfire را به‌صورت خودکار و Idempotent اجرا کند.

#### Scenario: Starting backend against an empty PostgreSQL database
- **WHEN** کانتینر `backend` روی یک دیتابیس PostgreSQL جدید بالا می‌آید
- **THEN** تمام جداول با Migration ساخته شده، مناسبت‌های دائمی و مدیران سیستم Seed می‌شوند، جاب‌های دوره‌ای ثبت می‌گردند و اندپوینت `/health` وضعیت `Healthy` برمی‌گرداند

### Requirement: Retirement of In-Memory Mock Server Endpoints
فرانت‌اند Nuxt 4 MUST فاقد شبیه‌ساز `DataStore` درون‌حافظه‌ای و اندپوینت‌های ماک `server/api/` باشد.

#### Scenario: Production build succeeds without mock storage
- **WHEN** بیلد تولیدی Nuxt 4 در `Dockerfile` اجرا می‌شود
- **THEN** بیلد بدون هیچ‌گونه وابستگی به `server/utils/storage.ts` با موفقیت کامل انجام می‌شود

### Requirement: Production Multi-Origin Reverse Proxy and Dual Frontend Targets
ساختار استقرار تولیدی (`docker-compose.prod.yml` و `Caddyfile`) MUST ترافیک دامنه اصلی (`chikado.fun`) را به سرویس `frontend` (`NUXT_APP_TARGET=web`) و ترافیک ساب‌دامین مدیریت (`admin.chikado.fun`) را به سرویس `admin-frontend` (`NUXT_APP_TARGET=admin`) هدایت کند، فشرده‌سازی پاسخ را برای `/api/v1/realtime/*` غیرفعال نگه دارد، و ریدایرکت `www` و هدرهای امنیتی استاندارد را اعمال نماید.

#### Scenario: Reverse proxy routes realtime SSE without buffering or compression
- **WHEN** کلاینت از طریق Caddy به `/api/v1/realtime/events` متصل می‌شود
- **THEN** پاسخ بدون فشرده‌سازی `zstd`/`gzip` به صورت استریم به کلاینت تحویل داده می‌شود

### Requirement: Installable PWA Shell and SSR-Safe Theme Persistence
اپلیکیشن وب اصلی SHALL قابلیت نصب به‌عنوان PWA (`manifest.webmanifest` و `sw.js`) را فراهم کند، مسیر ریشه `/` (`start_url`) را برای درخواست‌های SSR بدون نشست با وضعیت HTTP `200 OK` رندر نماید تا نصب WebAPK با خطای ریدایرکت مواجه نشود، و وضعیت تم روشن/تیره را از طریق کوکی SSR (`chikado-theme`)، اسکریپت پیش از رندر و فال‌بک تنظیمات سیستم‌عامل همراه با افکت View Transition لبه چپ همگام نگه دارد.

#### Scenario: Unauthenticated SSR request to PWA start URL
- **WHEN** مرورگر یا سرویس بررسی WebAPK درخواست SSR بدون کوکی نشست به `/` ارسال می‌کند
- **THEN** سرور پاسخ `200 OK` برمی‌گرداند و هدایت به `/login` در کلاینت پس از هیدریشن انجام می‌شود

#### Scenario: Theme preference survives SSR without light-theme flash
- **WHEN** کاربر تم را به تاریک تغییر می‌دهد و صفحه را مجدداً بارگذاری می‌کند
- **THEN** کوکی `chikado-theme` و اسکریپت پیش از رندر در `<head>` کلاس `dark` را پیش از اولین رندر اعمال می‌کنند
