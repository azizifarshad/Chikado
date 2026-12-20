# user-auth Specification

## Purpose

این قابلیت ثبت‌نام کاربر با تایید اجباری شماره موبایل، ورود دوحالته (رمز عبور یا کد یک‌بارمصرف)، بازیابی رمز عبور و مدیریت نشست امن با JWT و Refresh Token در HttpOnly Cookie را فراهم می‌کند.

## Requirements

### Requirement: User Registration Requires Mandatory Fields and Phone OTP Verification
سیستم SHALL هنگام ثبت‌نام، `Username`، `PhoneNumber`، `Password` (حداقل ۶ کاراکتر) و `BirthDate` را به‌صورت اجباری و `Name` و `Gender` را به‌صورت اختیاری دریافت کند؛ شماره موبایل ایران را به `+989XXXXXXXXX` نرمال‌سازی و نام کاربری را طبق قواعد استاندارد اعتبارسنجی نماید، رمز عبور را هش کند و حساب را پس از تایید OTP پیامکی فعال (`IsPhoneVerified = true`) کند.

#### Scenario: Successful registration and OTP verification
- **WHEN** کاربر اطلاعات معتبر (`username`, `phoneNumber`, `password`, `birthDate`, و در صورت ارسال `name` و `gender`) را ارسال و سپس کد OTP دریافتی را تایید می‌کند
- **THEN** حساب کاربری با `IsPhoneVerified = true` فعال شده و کوکی‌های `HttpOnly` نشست برای او صادر می‌شوند

#### Scenario: Duplicate username or phone number on registration
- **WHEN** کاربر با `username` یا `phoneNumber` تکراری و تاییدشده ثبت‌نام می‌کند
- **THEN** سیستم درخواست را با کد وضعیت `409 Conflict` رد می‌کند

#### Scenario: Invalid username format or Iran phone number
- **WHEN** کاربر نام کاربری که با عدد شروع شود، فاقد حرف انگلیسی باشد یا کاراکتر غیرمجاز داشته باشد، یا شماره موبایلی غیرمعتبر ارسال کند
- **THEN** سیستم درخواست را با کد وضعیت `400 Bad Request` و پیام خطای فارسی رد می‌کند

### Requirement: Dual-Mode Login (Password or SMS OTP)
سیستم MUST از دو روش ورود `(Username یا PhoneNumber) + Password` و `PhoneNumber + OTP` پشتیبانی کند؛ در فرانت‌اند ورود، تشخیص پویای نام کاربری در برابر شماره موبایل (`inputmode="text"`) را بدون تغییر حالت نام کاربری حفظ نماید، در حالت موبایل برای شروع با `9` به‌صورت خودکار `0` اضافه کند، و هنگام درخواست OTP ورود برای شماره ثبت‌نام‌نشده کاربر را به ثبت‌نام با شماره پیش‌پر هدایت کند.

#### Scenario: Login with username or phone and password
- **WHEN** کاربر تاییدشده، `username` یا `phoneNumber` را به همراه `password` صحیح ارسال می‌کند
- **THEN** سیستم بدون ارسال پیامک، JWT Access Token و Refresh Token را در کوکی‌های `HttpOnly` تنظیم می‌کند

#### Scenario: Login with phone number and valid OTP
- **WHEN** کاربر درخواست OTP داده و کد معتبر را پیش از انقضا ارسال می‌کند
- **THEN** سیستم کد را مصرف (Invalidate) کرده و کوکی‌های نشست را صادر می‌کند

#### Scenario: Login fails with invalid credentials
- **WHEN** کاربر رمز عبور نادرست یا کد OTP منقضی/نامعتبر ارسال می‌کند
- **THEN** سیستم پاسخ `401 Unauthorized` برمی‌گرداند و نشستی صادر نمی‌کند

#### Scenario: Unregistered phone requests login OTP
- **WHEN** کاربری با شماره موبایل تاییدنشده یا ثبت‌نام‌نشده درخواست OTP ورود (`purpose = Login`) می‌دهد
- **THEN** سیستم پاسخ `404 Not Found` برمی‌گرداند و کلاینت کاربر را به صفحه ثبت‌نام با شماره موبایل پیش‌پر هدایت می‌کند

#### Scenario: Login identifier preserves username mode when starting with a letter or underscore
- **WHEN** کاربر در فیلد شناسه ورود عبارتی مانند `ali912` یا `_user9` را تایپ می‌کند
- **THEN** فیلد در حالت «نام کاربری» باقی می‌ماند، صفر به ابتدا اضافه نمی‌شود، محدودیت ۱۱ کاراکتر اعمال نمی‌شود و کیبورد متنی (`inputmode="text"`) حفظ می‌گردد

#### Scenario: Login identifier auto-prepends 0 when starting with 9
- **WHEN** کاربر در فیلد شناسه ورود ابتدا رقم `9` را تایپ می‌کند یا شماره `9123456789` را می‌چسباند
- **THEN** فیلد به حالت «شماره موبایل» تغییر کرده، `0` به ابتدا اضافه می‌شود (`09...` / `09123456789`) و اعتبارسنجی عددی حداکثر ۱۱ رقم اعمال می‌گردد

### Requirement: OTP Rate Limiting and Expiration
سیستم MUST کدهای OTP را با زمان انقضای کوتاه در Redis ذخیره کرده و ارسال مجدد یا تلاش‌های نامعتبر را محدود کند.

#### Scenario: Excessive OTP requests within cooldown window
- **WHEN** کاربر پیش از پایان بازه مجاز مجدداً درخواست ارسال OTP می‌دهد
- **THEN** سیستم درخواست را با کد وضعیت `429 Too Many Requests` رد می‌کند

### Requirement: Secure Session Refresh and Logout
سیستم SHALL امکان تمدید نشست لغزنده تا ۳۶۵ روز را با چرخش Refresh Token (Token Rotation)، تنظیم دامنه مشترک کوکی (`Jwt:CookieDomain` مثلاً `.chikado.fun` همراه با پاک‌سازی کوکی‌های قدیمی host-only و مسیر `/api/v1/auth`) برای ورود یکپارچه میان دامنه اصلی و پنل مدیریت (`admin.*`)، تمدید خودکار و همگام‌شده هنگام خطای `401` در SSR و کلاینت، و ابطال نشست هنگام خروج (`logout`) فراهم کند.

#### Scenario: Refreshing an active session
- **WHEN** کلاینت یا لایه SSR با داشتن Refresh Token معتبر درخواست `/api/v1/auth/refresh` ارسال می‌کند
- **THEN** توکن قبلی با ثبت `ReplacedAt` چرخش داده شده و Access Token و Refresh Token جدید در کوکی‌های `HttpOnly` با مسیر `/` تنظیم می‌شوند

### Requirement: SMS Delivery Providers (Melipayamak Pattern and Mock)
سرویس ارسال پیامک MUST هم از ارسال واقعی با الگوی ملی‌پیامک (`BaseServiceNumber` / کنسول اشتراکی) و هم از حالت آزمایشی (`Mock`) پشتیبانی کند و در محیط‌های بدون درگاه واقعی، کد یک‌بارمصرف را طبق پیکربندی آزمایشی بررسی نماید.

#### Scenario: Melipayamak pattern SMS delivery fails upstream
- **WHEN** سرویس پیامک در زمان ارسال کد تایید با خطای ارتباطی یا سرویس مواجه شود
- **THEN** سیستم درخواست OTP را با کد وضعیت `502 Bad Gateway` و پیام فارسی مناسب رد می‌کند

### Requirement: Iran Mobile Phone Auto-Zero Input Normalization
تمام ورودی‌های شماره موبایل در رابط کاربری MUST ارقام فارسی/عربی را به انگلیسی تبدیل کنند، شماره‌های شروع‌شده با `0` را به‌صورت عادی ادامه دهند، برای شروع با `9` به‌صورت خودکار `0` را به ابتدا اضافه کنند (`09...`) و فرمت‌های بین‌المللی چسبانده‌شده (`+989...`، `00989...`، `989...`) را به `09xxxxxxxxx` نرمال‌سازی کرده و محدودیت‌های قبلی فیلدها را حفظ نمایند.

#### Scenario: User types Iranian mobile starting with 0
- **WHEN** کاربر در فیلد شماره موبایل ابتدا رقم `0` و سپس `9123456789` را وارد می‌کند
- **THEN** مقدار فیلد بدون افزودن صفر اضافی برابر `09123456789` باقی می‌ماند

#### Scenario: User starts Iranian mobile with 9 without leading 0
- **WHEN** کاربر در فیلد شماره موبایل یا صفحه بازیابی رمز عبور و ثبت‌نام ابتدا رقم `9` (یا `۹`) را وارد می‌کند
- **THEN** سیستم بلافاصله مقدار را به `09` تبدیل می‌کند و کاربر ادامه شماره را به‌صورت `09123456789` تکمیل می‌نماید

#### Scenario: User pastes international Iran phone format
- **WHEN** کاربر شماره‌ای با فرمت `+989123456789` یا `00989123456789` یا `989123456789` را در فیلد شماره موبایل یا شناسه ورود می‌چسباند
- **THEN** مقدار فیلد پیش از اعمال برش طول ۱۱ کاراکتری به `09123456789` نرمال‌سازی می‌شود

#### Scenario: User types non-0 and non-9 starting digit
- **WHEN** کاربر در فیلد شماره موبایل ابتدا رقمی غیر از `0` و `9` (مانند `5`) وارد می‌کند
- **THEN** صفر به ابتدای آن اضافه نمی‌شود و اعتبارسنجی موجود شماره نامعتبر را گزارش می‌کند
