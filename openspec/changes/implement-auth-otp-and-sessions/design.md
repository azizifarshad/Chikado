# Design

## Context

بر اساس `ADR-003` و `ADR-006`، این تغییر ماژول کامل احراز هویت را روی پایگاه داده PostgreSQL (ساخته‌شده در Change 2) و Redis پیاده‌سازی کرده و صفحات احراز هویت فرانت‌اند Nuxt 4 را به بک‌اند `.NET 10` متصل می‌کند.

## Goals / Non-Goals

**Goals:**
- استانداردسازی نرمال‌سازی شماره موبایل ایران (`+989xxxxxxxxx`) و نام کاربری (`lowercase`, `trim`).
- استفاده از `PasswordHasher<User>` (PBKDF2 داخلی ASP.NET Core Identity) یا `Argon2` برای هش رمز عبور بدون نگهداری رمز خام.
- پیاده‌سازی `IOtpStore` روی Redis (`StackExchange.Redis`):
  - کلید OTP: `otp:{purpose}:{phone}` با `TTL = 120s` و شمارنده تلاش نامعتبر (حداکثر ۵ بار).
  - کلید Cooldown: `otp:cooldown:{phone}` با `TTL = 60s` برای جلوگیری از اسپم پیامک (`429`).
- پیاده‌سازی `ISmsSender`:
  - `MelipayamakSmsSender` با `HttpClient` و پیکربندی از `Sms:*`
  - `MockSmsSender` در محیط توسعه/تست (ثبت کد در لاگ با سطح Debug فقط در Development).
- پیاده‌سازی JWT Bearer (`JwtBearerDefaults.AuthenticationScheme`) به همراه خواندن خودکار توکن از کوکی `HttpOnly` (`chikado_access_token`) در `OnMessageReceived` تا هم SSR و هم کلاینت با یک مکانیزم استاندارد احراز شوند.
- ذخیره هش Refresh Token (`SHA-256`) در جدول `refresh_tokens` و تنظیم کوکی `chikado_refresh_token` (`HttpOnly`, `SameSite=Lax`, `Path=/api/v1/auth`).

**Non-Goals:**
- پیاده‌سازی اندپوینت‌های پروفایل، ویش‌لیست، تقویم و مخاطبین (در Changeهای ۴ تا ۶ انجام می‌شوند).
- حذف اندپوینت‌های ماک `server/api/` که هنوز صفحات غیر-Auth از آن‌ها استفاده می‌کنند.

## Decisions

1. **خواندن JWT از HttpOnly Cookie در `JwtBearerEvents.OnMessageReceived`:**
   - *دلیل:* به این ترتیب `UseAuthentication()` و `[Authorize]` استاندارد ASP.NET Core بدون تغییر کار می‌کنند و هم‌زمان توکن از دسترس XSS در جاوااسکریپت دور می‌ماند.
2. **ثبت‌نام دوعملیاتی با حساب غیرفعال تا تایید OTP:**
   - *دلیل:* کاربر با `IsPhoneVerified = false` ثبت می‌شود (یا در صورت تکرار ثبت‌نام برای شماره تاییدنشده، OTP جدید صادر می‌شود)، و تنها پس از تایید OTP، `IsPhoneVerified = true` شده و کوکی نشست صادر می‌گردد.

## Risks / Trade-offs

- **ارسال کوکی بین پورت `3000` (Nuxt) و `8080` (API) در توسعه محلی:** در مرورگرها `localhost` به عنوان `same-site` شناخته می‌شود؛ کافی است CORS با `AllowCredentials()` و `WithOrigins("http://localhost:3000")` تنظیم شود.
