# معماری پروژه چیکادو (Chikado Architecture)

این مستند معماری فعلی پروژه **چیکادو (Chikado)** را در قالب یک **Monorepo** شامل فرانت‌اند **Nuxt 4** (با دو تارگت `web` و `admin`)، پروکسی سبک **Nitro**، بک‌اند **ASP.NET Core (.NET 10)** با معماری **Clean Architecture / Modular Monolith**، پایگاه داده **PostgreSQL**، کش **Redis**، پردازش پس‌زمینه **Hangfire**، استقرار کانتینری **Docker + Caddy** و مدیریت تغییرات **OpenSpec** شرح می‌دهد.

---

## ۱. ساختار کلی مخزن (Monorepo Structure)

```text
Chikado/
├── app/                                # فرانت‌اند Nuxt 4 (Application Root)
│   ├── app.vue                         # کامپوننت ریشه برنامه
│   ├── admin/pages/                    # صفحات اختصاصی پنل مدیریت (target=admin)
│   │   ├── index.vue                   # داشبورد مدیریت کاربران و روابط
│   │   └── login.vue                   # ورود اختصاصی مدیران
│   ├── assets/css/style.css            # استایل‌های پایه و توکن‌های تم روشن/تیره Tailwind v4
│   ├── components/                     # کامپوننت‌های رابط کاربری (Auto-imported)
│   │   ├── admin/                      # مودال‌های ویرایش و روابط کاربر در پنل ادمین
│   │   ├── contacts/                   # مدیریت مخاطبین و تطبیق دفترچه تلفن
│   │   ├── feedback/                   # لیست خصوصی بازخوردها و پاسخ‌های مدیریت
│   │   ├── profile/                    # پروفایل، لیست دنبال‌کنندگان و مودال دعوت
│   │   └── wishlist/                   # لیست‌های کادو، دوستان ویژه و جزئیات آیتم
│   ├── composables/                    # منطق واکنش‌گرا سمت کلاینت و SSR
│   │   ├── useAdmin.ts
│   │   ├── useApiFetch.ts              # کلاینت API با رفرش خودکار نشست روی 401
│   │   ├── useAuth.ts                  # مدیریت نشست HttpOnly Cookie در SSR و کلاینت
│   │   ├── useContacts.ts
│   │   ├── useFeedback.ts
│   │   ├── useGoBack.ts
│   │   ├── useNotifications.ts
│   │   ├── useNotify.ts
│   │   ├── useOtpCooldown.ts
│   │   ├── usePushNotifications.ts     # ثبت اشتراک Web Push (VAPID)
│   │   ├── usePwaInstall.ts
│   │   ├── useRealtime.ts              # کلاینت SSE برای رویدادهای بلادرنگ
│   │   ├── useTheme.ts                 # همگام‌سازی تم با کوکی SSR و View Transition
│   │   ├── useUsers.ts
│   │   └── useWishlist.ts
│   ├── layouts/
│   │   ├── default.vue                 # لایه اصلی اپلیکیشن وب
│   │   └── admin.vue                   # لایه اختصاصی پنل مدیریت
│   ├── middleware/
│   │   └── auth.global.ts              # محافظت مسیرها برای web و admin + رفتار start_url PWA
│   ├── pages/                          # مسیرهای صفحات اپلیکیشن وب
│   ├── plugins/                        # پلاگین‌های کلاینت (auth-session, pwa, realtime, toast)
│   └── utils/                          # ابزارهای فرمت، تاریخ جلالی، کراپ/HEIC، اعتبارسنجی
│
├── server/                             # لایه Nitro BFF / Proxy
│   ├── api/about/index.get.ts          # داده ایستا برای صفحه درباره ما
│   └── routes/
│       ├── api/v1/[...path].ts         # پروکسی درخواست‌های API به بک‌اند .NET
│       ├── api/v1/realtime/events.get.ts # استریم SSE از بک‌اند به کلاینت
│       └── uploads/[...path].get.ts    # پروکسی فایل‌های آپلودشده
│
├── shared/types/                       # قراردادهای TypeScript مشترک کلاینت و سرور
│   ├── about.ts
│   ├── admin.ts
│   ├── auth.ts
│   ├── calendar.ts
│   ├── contact.ts
│   ├── feedback.ts
│   ├── index.ts
│   ├── notification.ts
│   ├── user.ts
│   └── wishlist.ts
│
├── backend/                            # بک‌اند ASP.NET Core (.NET 10)
│   ├── Chikado.sln
│   ├── src/
│   │   ├── Chikado.Domain/             # موجودیت‌ها (Entities) و Enumها
│   │   ├── Chikado.Application/        # قراردادها (Contracts)، اینترفیس‌ها و قوانین دامنه
│   │   ├── Chikado.Infrastructure/     # EF Core (Npgsql)، Redis، Hangfire، Melipayamak، WebPush، SSE، Storage
│   │   └── Chikado.Api/                # Minimal API Endpoints، احراز هویت JWT، Serilog و /health
│   └── tests/
│       ├── Chikado.UnitTests/          # تست‌های واحد
│       └── Chikado.IntegrationTests/   # تست‌های یکپارچه اندپوینت‌ها و دیتابیس
│
├── openspec/                           # مشخصات سیستم و چرخه تغییرات OpenSpec
│   ├── config.yaml                     # پیکربندی schema: spec-driven
│   ├── adrs/                           # تصمیمات معماری (ADR-001 تا ADR-006)
│   ├── specs/                          # مشخصات مرجع قابلیت‌های سیستم
│   └── changes/                        # تغییرات فعال و آرشیوشده (archive/)
│
├── public/                             # فایل‌های استاتیک، آیکون‌های PWA، sw.js، manifest.webmanifest و فونت‌ها
├── nuxt.config.ts                      # پیکربندی Nuxt 4 و جداسازی تارگت web / admin
├── docker-compose.yml                  # استک توسعه محلی
├── docker-compose.prod.yml             # استک تولید همراه با Caddy
└── Caddyfile                           # مسیریابی chikado.fun و admin.chikado.fun
```

---

## ۲. لایه‌های بک‌اند (.NET 10) و داده‌ها

### مدل‌های دامنه (`Chikado.Domain/Entities`)
- **`User`**: هویت یکتا (`Username`, `PhoneNumber`)، `PasswordHash`، `BirthDate`، `Gender`، `Role` (`User`/`Admin`)، `IsPhoneVerified`، آواتار و کاور.
- **`UserFollow`**: روابط دنبال‌کردن با وضعیت `Pending` / `Accepted` برای محاسبه دنبال‌شدگان متقابل (Mutual Follow).
- **`RefreshToken`**: توکن‌های نشست برای چرخش امن (Token Rotation) و ثبت `ReplacedAt` / `RevokedAt`.
- **`Wishlist` / `WishlistAllowedViewer` / `WishlistItem` / `GiftReservation` / `WishlistFavorite`**: لیست‌های کادوی دوگانه (`Followers` و `CloseFriends`)، کاربران مجاز لیست دوستان ویژه، آیتم‌ها، علاقه‌مندی‌ها و رزرو تک‌نفره با قید یکتایی فعال روی `WishlistItemId`.
- **`Contact`**: مخاطبین ذخیره‌شده کاربر با نام نمایشی سفارشی.
- **`CalendarEvent`**: مناسبت‌های تقویم شمسی از منابع `System`، `Admin` و `User` با تکرار سالانه و `ExcludedYears`.
- **`Notification` / `PushSubscription` / `SentReminder`**: اعلان‌های سیستم، اشتراک‌های Web Push مرورگر و رکوردهای جلوگیری از ارسال مجدد یادآوری همراه با پشتیبانی از `ReminderGroupKey` و `IsReminderMuted`.
- **`Feedback` / `FeedbackReply`**: بازخوردهای خصوصی کاربران (همراه با حداکثر ۴ تصویر آپلودی در `/uploads/feedback/`) و پاسخ‌های مدیریت همراه با ارسال اعلان `System` به `/feedback`.

### پردازش پس‌زمینه و ارتباطات
- **Hangfire (با ذخیره‌سازی PostgreSQL):**
  - `BirthdayReminderJob`: ارسال یادآوری‌های ۱۰، ۷، ۱ و ۰ روز مانده به تولد دوستان و مناسبت‌های شخصی در بازه‌های مجاز وقت تهران (`12:30-14:30`, `18:00-19:00`, `20:00-21:00`).
  - `CalendarOccasionSyncJob`: همگام‌سازی دوره‌ای مناسبت‌های قمری با کش ۳۰ روزه در Redis.
- **Realtime و Push:** جریان SSE در `SseRealtimeNotifier` و ارسال رمزنگاری‌شده `aes128gcm` با کلیدهای VAPID در `WebPushService`.
- **Startup Bootstrap (`Chikado.Api/Program.cs`):** خارج از محیط `Testing`، Migrationهای EF Core، `SystemCalendarSeeder` و `SystemAdminSeeder` به‌صورت خودکار و Idempotent در startup اجرا می‌شوند.

---

## ۳. اندپوینت‌های API بک‌اند (`Chikado.Api/Endpoints`)

### احراز هویت (`/api/v1/auth` و `/api/v1/admin/auth`)
- `POST /api/v1/auth/register` — ثبت‌نام با نام کاربری، موبایل ایران، رمز عبور، تاریخ تولد و جنسیت + ارسال OTP
- `POST /api/v1/auth/verify-otp` — تایید شماره موبایل و صدور کوکی‌های `HttpOnly`
- `POST /api/v1/auth/send-otp` — ارسال کد یک‌بارمصرف (ثبت‌نام، ورود، بازیابی رمز) با Rate Limit در Redis
- `POST /api/v1/auth/login` — ورود با نام کاربری یا شماره موبایل + رمز عبور
- `POST /api/v1/auth/login-otp` — ورود با شماره موبایل + OTP
- `POST /api/v1/auth/refresh` — چرخش Refresh Token و تمدید نشست
- `POST /api/v1/auth/logout` — ابطال توکن و پاک‌سازی کوکی‌ها
- `POST /api/v1/auth/reset-password` — بازنشانی رمز عبور با OTP
- `GET /api/v1/auth/me` — دریافت اطلاعات کاربر جاری احرازشده
- `POST /api/v1/admin/auth/login` — ورود اختصاصی مدیران (`Admin`)

### پروفایل و روابط کاربران (`/api/v1/profile` و `/api/v1/users`)
- `GET /api/v1/profile` و `PATCH /api/v1/profile` — دریافت و ویرایش پروفایل شخصی
- `POST` / `DELETE /api/v1/profile/avatar` و `/api/v1/profile/cover` — آپلود یا بازگردانی آواتار و کاور پیش‌فرض
- `GET /api/v1/profile/follow-requests` و `/api/v1/profile/follow-requests/sent` — درخواست‌های دنبال‌کردن دریافتی و ارسالی
- `POST /api/v1/profile/follow-requests/{followerId}/accept|reject` و `DELETE /api/v1/profile/followers/{followerId}`
- `GET /api/v1/users/search?q=` — جستجو با تطابق دقیق نام کاربری نرمال‌سازی‌شده
- `GET /api/v1/users/{id}`، `POST /api/v1/users/{id}/follow`، `GET /api/v1/users/{id}/followers` و `/following` (محدود به مالک)

### لیست کادو و رزرو (`/api/v1/users/{id}/wishlist`, `/api/v1/wishlist`, `/api/v1/profile/wishlists`)
- `GET` / `POST /api/v1/users/{id}/wishlist` و `GET /api/v1/users/{id}/wishlist/{itemId}` — مشاهده (با حذف هویت رزروکننده از سرور) و افزودن آیتم
- `PATCH` / `DELETE /api/v1/wishlist/items/{itemId}` — ویرایش، تغییر لیست و حذف آیتم با پاک‌سازی تصاویر بلااستفاده
- `POST /api/v1/wishlist/upload-image` — آپلود تصویر هدیه
- `POST /api/v1/users/{id}/wishlist/{itemId}/reserve` و `.../favorite` — رزرو تک‌نفره و علاقه‌مندی
- `GET /api/v1/profile/reserved` — کادوهای رزروشده توسط کاربر جاری
- `PATCH` / `DELETE /api/v1/profile/wishlists/{visibility}`، `PATCH /api/v1/profile/wishlists/{visibility}/privacy` و `GET`/`POST`/`DELETE /api/v1/profile/wishlists/close-friends`

### تقویم، مخاطبین، اعلان‌ها، Push، Realtime و سلامت
- `GET` / `POST` `/api/v1/calendar/events`، `PUT` / `DELETE /api/v1/calendar/events/{id}` و `POST /api/v1/admin/calendar/events`
- `GET` / `POST` `/api/v1/contacts`، `PATCH` / `DELETE /api/v1/contacts/{id}` و `POST /api/v1/contacts/match-phones`
- `GET` / `DELETE /api/v1/notifications`، `PATCH /api/v1/notifications/{id}/read`، `POST /api/v1/notifications/{id}/mute-reminder`، `POST /api/v1/notifications/mark-all-read`، `DELETE /api/v1/notifications/{id}`
- `GET /api/v1/push/vapid-public-key`، `POST /api/v1/push/subscribe`، `POST /api/v1/push/unsubscribe`
- `GET /api/v1/realtime/events` (SSE) و `GET /health`

### پنل مدیریت و بازخورد (`/api/v1/admin` و `/api/v1/feedback`)
- `GET /api/v1/feedback` و `POST /api/v1/feedback` و `POST /api/v1/feedback/upload-image` — ثبت و مشاهده بازخوردهای خصوصی کاربر (و مشاهده کامل توسط مدیر)
- `POST /api/v1/feedback/{id}/replies` و `DELETE /api/v1/feedback/{id}` (همراه با مسیرهای معادل `/api/v1/admin/feedback`) — پاسخ مدیر (با اعلان، Realtime و Push) و حذف بازخورد همراه با پاک‌سازی تصاویر
- `GET /api/v1/admin/users` — فهرست کاربران و آمار روابط
- `GET /api/v1/admin/users/{id}/relations` — مشاهده مخاطبین، دنبال‌کنندگان و دنبال‌شوندگان کاربر
- `PATCH` / `DELETE /api/v1/admin/users/{id}` — ویرایش یا حذف کاربر با حفاظت از مدیر جاری، مدیران اصلی (`AdminIdentity`) و آخرین مدیر سیستم

---

## ۴. استقرار و جریان توسعه OpenSpec

- **محیط توسعه:** اجرای سرویس‌های `postgres`، `redis`، `backend`، `frontend` (`NUXT_APP_TARGET=web`) و `admin-frontend` (`NUXT_APP_TARGET=admin`) از طریق `docker-compose.yml` یا اجرای محلی Nuxt (`npm run dev`) و `.NET`.
- **محیط تولید:** سرویس `caddy` در `docker-compose.prod.yml` دامنه اصلی را به `frontend` و ساب‌دامین `admin.*` را به `admin-frontend` مسیریابی می‌کند و فشرده‌سازی را برای مسیر `/api/v1/realtime/*` غیرفعال نگه می‌دارد.
- **توسعه مبتنی بر مشخصات (OpenSpec):** تمام تغییرات جدید ابتدا در `openspec/changes/<change-name>/` (`proposal.md`, `specs/`, `design.md`, `tasks.md`) تعریف و پس از پیاده‌سازی و اعتبارسنجی با `openspec/specs/` همگام و آرشیو می‌شوند.
