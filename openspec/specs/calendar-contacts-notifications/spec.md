# calendar-contacts-notifications Specification

## Purpose

این قابلیت تقویم شمسی (شامل مناسبت‌های سیستمی، ادمین، شخصی و تولد خودکار Mutual Followها)، مدیریت مخاطبین و اعلان‌های سیستم با پردازش پس‌زمینه Hangfire را فراهم می‌کند.

## Requirements

### Requirement: Calendar Combines System, Admin, User Events and Mutual Follow Birthdays
سیستم SHALL در خروجی تقویم کاربر احرازشده، مناسبت‌های دائمی ایرانی و جهانی (`SystemCalendarSeeder`)، مناسبت‌های قمری همگام‌سازی‌شده توسط جاب ماهانه (`CalendarOccasionSyncJob` با کش ۳۰ روزه در Redis)، مناسبت‌های ادمین، مناسبت‌های شخصی همان کاربر و تولد خودکار دنبال‌شدگان متقابل (Mutual Follow) را همراه با فیلتر دسته‌بندی در UI برگرداند.

#### Scenario: Mutual follow birthday appears automatically in calendar
- **WHEN** کاربر A و کاربر B یکدیگر را دنبال می‌کنند (Mutual Follow) و کاربر A درخواست `GET /api/v1/calendar/events` ارسال می‌کند
- **THEN** تولد کاربر B به صورت خودکار با تقویم جلالی (`jm`, `jd`, `repeat: "yearly"`) در لیست مناسبت‌ها برگردانده می‌شود

#### Scenario: Non-admin user cannot create admin calendar events
- **WHEN** کاربر عادی درخواست ایجاد مناسبت در مسیر ادمین ارسال می‌کند
- **THEN** سیستم درخواست را با کد `403 Forbidden` رد می‌کند

#### Scenario: Monthly occasion sync populates lunar events without duplicates
- **WHEN** جاب `CalendarOccasionSyncJob` برای سال شمسی جاری و سال بعد اجرا می‌شود
- **THEN** مناسبت‌های قمری استخراج‌شده بدون تکرار در پایگاه داده درج یا به‌روزرسانی شده و وضعیت همگام‌سازی سال در Redis ثبت می‌شود

### Requirement: Owner-Scoped Contacts and Notifications Management
کاربر احرازشده MUST تنها به مخاطبین و اعلان‌های متعلق به خودش دسترسی داشته باشد و بتواند فهرست مخاطبین گوشی خود را برای تطبیق با کاربران ثبت‌نام‌شده به `POST /api/v1/contacts/match-phones` ارسال کرده و وضعیت یکپارچه دنبال‌کردن یا دعوت پیامکی را مشاهده نماید.

#### Scenario: User cannot modify or delete another user's contact or notification
- **WHEN** کاربر تلاش می‌کند مخاطب یا اعلان متعلق به کاربر دیگر را ویرایش یا حذف کند
- **THEN** سیستم دسترسی را مسدود کرده و پاسخ `404 Not Found` یا `403 Forbidden` برمی‌گرداند

#### Scenario: Phonebook matching identifies registered users and unjoined contacts
- **WHEN** کاربر احرازشده آرایه‌ای از نام و شماره موبایل مخاطبین گوشی را به `POST /api/v1/contacts/match-phones` ارسال می‌کند
- **THEN** سیستم شماره‌ها را نرمال‌سازی کرده، کاربران تاییدشده مطابق را با وضعیت فالو برمی‌گرداند و برای شماره‌های ثبت‌نام‌نشده امکان ارسال دعوت پیامکی در UI فراهم می‌شود

### Requirement: Daily Birthday Reminder Background Job
سیستم SHALL یک جاب زمان‌بندی‌شده دوره‌ای در Hangfire (`BirthdayReminderJob`) برای تولید اعلان‌های یادآوری ۱۰، ۷، ۱ و ۰ روز مانده به تولد دوستان (دنبال‌شوندگان تاییدشده) و مناسبت‌های شخصی کاربر اجرا کند؛ این یادآوری‌ها MUST بر اساس زمان‌بندی دترمینستیک در بازه‌های مجاز وقت تهران (`12:30-14:30`, `18:00-19:00`, `20:00-21:00`)، با یکتایی `SentReminder` و با رعایت پرچم سکوت (`mute-reminder`) ارسال شوند.

#### Scenario: Birthday reminder job creates notification once per day
- **WHEN** جاب یادآوری در روزی که تولد یک دوست یا مناسبت شخصی با یکی از نقاط عطف ۱۰، ۷، ۱ یا ۰ روزه تطابق دارد در بازه زمانی مجاز تهران اجرا می‌شود
- **THEN** یک اعلان از نوع `Event` برای کاربر ثبت شده و از طریق SSE و Web Push ارسال می‌گردد و اجرای مجدد جاب در همان روز اعلان تکراری ایجاد نمی‌کند

#### Scenario: User mutes a reminder group
- **WHEN** کاربر درخواست `POST /api/v1/notifications/{id}/mute-reminder` را برای یک اعلان یادآوری ارسال می‌کند
- **THEN** اعلان خوانده و بی‌صدا شده و یادآوری‌های آتی آن `ReminderGroupKey` دیگر برای او ایجاد نمی‌شوند

### Requirement: Real-Time SSE Event Stream and Web Push Delivery
سیستم MUST یک جریان بلادرنگ Server-Sent Events در مسیر `GET /api/v1/realtime/events` (با heartbeat دوره‌ای) و پشتیبانی کامل از Web Push با استاندارد VAPID و رمزنگاری `aes128gcm` (`/api/v1/push/vapid-public-key`, `/api/v1/push/subscribe`, `/api/v1/push/unsubscribe`) برای ارسال اعلان درخواست‌های فالو و یادآوری‌های تولد و مناسبت ارائه دهد و اشتراک‌های منقضی (`404`/`410`) را به‌صورت خودکار پاک‌سازی نماید.

#### Scenario: User subscribes to Web Push notifications
- **WHEN** کاربر احرازشده اطلاعات معتبر اشتراک HTTPS مرورگر (`endpoint`, `p256dh`, `auth`) را به `POST /api/v1/push/subscribe` ارسال می‌کند
- **THEN** اشتراک در پایگاه داده ذخیره یا به‌روزرسانی شده و هنگام رویدادهای جدید برای او پیام Push ارسال می‌شود

#### Scenario: Authenticated client connects to SSE stream
- **WHEN** کلاینت احرازشده به `GET /api/v1/realtime/events` متصل می‌شود
- **THEN** سرور جریان `text/event-stream` را با رویداد `connected` باز کرده و تغییرات بلادرنگ فالو و اعلان‌ها را ارسال می‌کند

### Requirement: Two-Day Post-Date Reservation Expiration and Follow-Up Notifications
سیستم MUST دو روز پس از تاریخ هدف رزرو (`todayTehran >= TargetDate + 2 days`) و در بازه‌های زمانی مجاز تهران (با پشتیبانی جبران تأخیر پس از آن روز)، رزرو فعال را به‌صورت خودکار به وضعیت `Expired` تغییر دهد و برای هر دو طرف یک اعلان از نوع `Gift` با SSE و Web Push ارسال کند؛ اعلان صاحب لیست MUST بدون `ActorUserId` و بدون هیچ نشانه‌ای از هویت رزروکننده باشد.

#### Scenario: Reservation expires two days after target date and notifies both users privately
- **WHEN** جاب زمان‌بندی‌شده در روزی اجرا شود که دست‌کم ۲ روز از `TargetDate` یک رزرو فعال گذشته است
- **THEN** وضعیت رزرو به `Expired` تغییر می‌یابد تا آیتم و ظرفیت پروفایل آزاد شوند، یک اعلان با نوع `reservation_reserver_followup` برای رزروکننده ارسال می‌شود و یک اعلان با نوع `reservation_owner_followup` و `user = null` برای صاحب کادو ثبت و ارسال می‌گردد

### Requirement: Interactive Reservation Follow-Up Confirmation
کاربران دریافت‌کننده اعلان پیگیری MUST بتوانند در رابط کاربری اعلان‌ها و از طریق اندپوینت `POST /api/v1/notifications/{id}/reservation-response` پاسخ «بله» (`yes`) یا «خیر» (`no`) را ثبت کنند؛ پاسخ «بله» از سوی صاحب لیست MUST کادو را از ویش‌لیست حذف کرده و فایل تصویر بلااستفاده آن را از دیسک پاک کند.

#### Scenario: Owner confirms receiving the reserved gift
- **WHEN** صاحب ویش‌لیست روی اعلان پیگیری گزینه «بله، گرفتم» را ارسال کند
- **THEN** پاسخ `yes` ثبت شده، اعلان خوانده می‌شود و کادوی متناظر از ویش‌لیست مالک حذف گردیده و تصویر بدون ارجاع آن پاک‌سازی می‌شود

#### Scenario: Reserver or owner answers No to the follow-up question
- **WHEN** رزروکننده گزینه «نه، نخریدم» یا صاحب لیست گزینه «نه، نگرفتم» را ثبت کند
- **THEN** پاسخ `no` ثبت شده، اعلان خوانده می‌شود و آیتم همچنان بدون رزرو فعال در ویش‌لیست باقی می‌ماند
