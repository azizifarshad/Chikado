# user-auth Specification

## Purpose

این قابلیت ثبت‌نام کاربر با تایید اجباری شماره موبایل، ورود دوحالته (رمز عبور یا کد یک‌بارمصرف)، بازیابی رمز عبور و مدیریت نشست امن با JWT و Refresh Token در HttpOnly Cookie را فراهم می‌کند.

## Requirements

### Requirement: User Registration Requires Mandatory Fields and Phone OTP Verification
سیستم SHALL هنگام ثبت‌نام، فیلدهای `Username`، `PhoneNumber`، `Password` و `BirthDate` را به‌صورت اجباری دریافت کند، رمز عبور را به‌صورت امن هش نماید و حساب را پس از تایید کد یک‌بارمصرف (OTP) پیامکی فعال (`IsPhoneVerified = true`) کند.

#### Scenario: Successful registration and OTP verification
- **WHEN** کاربر اطلاعات معتبر (`username`, `phoneNumber`, `password`, `birthDate`) را ارسال و سپس کد OTP دریافتی را تایید می‌کند
- **THEN** حساب کاربری با `IsPhoneVerified = true` فعال شده و کوکی‌های `HttpOnly` نشست برای او صادر می‌شوند

#### Scenario: Duplicate username or phone number on registration
- **WHEN** کاربر با `username` یا `phoneNumber` تکراری و تاییدشده ثبت‌نام می‌کند
- **THEN** سیستم درخواست را با کد وضعیت `409 Conflict` رد می‌کند

### Requirement: Dual-Mode Login (Password or SMS OTP)
سیستم MUST از دو روش ورود پشتیبانی کند: ورود با `(Username یا PhoneNumber) + Password` و ورود با `PhoneNumber + OTP`.

#### Scenario: Login with username or phone and password
- **WHEN** کاربر تاییدشده، `username` یا `phoneNumber` را به همراه `password` صحیح ارسال می‌کند
- **THEN** سیستم بدون ارسال پیامک، JWT Access Token و Refresh Token را در کوکی‌های `HttpOnly` تنظیم می‌کند

#### Scenario: Login with phone number and valid OTP
- **WHEN** کاربر درخواست OTP داده و کد معتبر را پیش از انقضا ارسال می‌کند
- **THEN** سیستم کد را مصرف (Invalidate) کرده و کوکی‌های نشست را صادر می‌کند

#### Scenario: Login fails with invalid credentials
- **WHEN** کاربر رمز عبور نادرست یا کد OTP منقضی/نامعتبر ارسال می‌کند
- **THEN** سیستم پاسخ `401 Unauthorized` برمی‌گرداند و نشستی صادر نمی‌کند

### Requirement: OTP Rate Limiting and Expiration
سیستم MUST کدهای OTP را با زمان انقضای کوتاه در Redis ذخیره کرده و ارسال مجدد یا تلاش‌های نامعتبر را محدود کند.

#### Scenario: Excessive OTP requests within cooldown window
- **WHEN** کاربر پیش از پایان بازه مجاز مجدداً درخواست ارسال OTP می‌دهد
- **THEN** سیستم درخواست را با کد وضعیت `429 Too Many Requests` رد می‌کند

### Requirement: Secure Session Refresh and Logout
سیستم SHALL امکان تمدید نشست با چرخش Refresh Token (Token Rotation) و ابطال نشست هنگام خروج (`logout`) را فراهم کند.

#### Scenario: Refreshing an active session
- **WHEN** کلاینت با داشتن Refresh Token معتبر درخواست `/api/v1/auth/refresh` ارسال می‌کند
- **THEN** توکن قبلی باطل شده و Access Token و Refresh Token جدید در کوکی‌های `HttpOnly` تنظیم می‌شوند
