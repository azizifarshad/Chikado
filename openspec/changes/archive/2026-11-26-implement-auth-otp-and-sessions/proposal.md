# Proposal

## Why

در وضعیت فعلی، اندپوینت‌های `server/api/auth/*` در Nuxt صرفاً ماک هستند، رمز عبور بررسی نمی‌شود، شماره موبایل تایید نمی‌گردد و کلاینت هیچ نشست معتبری نگه نمی‌دارد. بر اساس ADR-003 و ADR-006، باید سیستم احراز هویت واقعی (ثبت‌نام با تایید OTP، ورود دوحالته با رمز عبور یا OTP، و نشست امن HttpOnly Cookie) در بک‌اند `.NET 10` پیاده‌سازی شود.

## What Changes

- پیاده‌سازی سرویس احراز هویت در `Chikado.Application` و `Chikado.Infrastructure` شامل:
  - ثبت‌نام با فیلدهای اجباری `Username`, `PhoneNumber`, `Password`, `BirthDate` و تایید اجباری شماره موبایل با OTP.
  - ورود دوحالته: `(Username یا PhoneNumber) + Password` و همچنین `PhoneNumber + OTP`.
  - بازیابی و تغییر رمز عبور با `PhoneNumber + OTP`.
  - تولید **JWT Access Token** کوتاه‌عمر و **Refresh Token** با چرخش امن و ذخیره در **HttpOnly Cookie (`SameSite=Lax`)**.
  - ذخیره کدهای OTP در **Redis** با انقضای کوتاه و محدودیت نرخ درخواست (Rate Limiting).
  - تعریف اینترفیس `ISmsSender` با پیاده‌سازی **Melipayamak** و `MockSmsSender` برای محیط توسعه/تست.
- افزودن اندپوینت‌های `/api/v1/auth/*` (`register`, `verify-otp`, `send-otp`, `login`, `login-otp`, `refresh`, `logout`, `me`, `forget-password`, `reset-password`) در `Chikado.Api`.
- به‌روزرسانی صفحات `login.vue`، `register.vue` و `forget.vue` در Nuxt 4 و افزودن `useAuth` Composable برای اتصال به بک‌اند `.NET 10`.

## Capabilities

### New Capabilities

- `user-auth`: ثبت‌نام همراه با تایید شماره موبایل (OTP)، ورود دوحالته (رمز عبور / OTP)، بازیابی رمز عبور، ارسال پیامک از طریق Melipayamak، مدیریت نرخ درخواست در Redis و نشست مبتنی بر JWT + Refresh Token در HttpOnly Cookie.

### Modified Capabilities

<!-- تغییری در specs قبلی ایجاد نمی‌شود -->

## Impact

- افزوده شدن ماژول Auth در `Chikado.Application`، `Chikado.Infrastructure` و `Chikado.Api`.
- افزوده شدن پکیج‌های `StackExchange.Redis`, `Microsoft.AspNetCore.Authentication.JwtBearer`, `BCrypt.Net-Next` (یا `Argon2`/ASP.NET `PasswordHasher`).
- به‌روزرسانی `app/pages/login.vue`، `app/pages/register.vue` و `app/pages/forget.vue` در فرانت‌اند.
- مرتبط با `ADR-003` و `ADR-006`.
