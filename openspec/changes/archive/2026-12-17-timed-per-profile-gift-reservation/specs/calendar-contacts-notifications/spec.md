# Spec Delta

## ADDED Requirements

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
