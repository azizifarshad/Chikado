# Spec Delta

## MODIFIED Requirements

### Requirement: Server-Side Reserver Identity Privacy
سرور MUST برای صاحب لیست همیشه `isReserved = false`، `reservedByMe = false`، `reservedBy = null` و `reservationDate = null` برگرداند؛ و برای بازدیدکنندگان غیرمالک مجاز، تنها وضعیت کلی `isReserved`، پرچم `reservedByMe` و مقدار `reservationDate` را (صرفاً وقتی `reservedByMe = true` است) بدون افشای هویت رزروکننده بازگرداند.

#### Scenario: Wishlist owner fetches their own wishlist
- **WHEN** صاحب لیست کادو درخواست `GET /api/v1/profile`، `GET /api/v1/users/{ownerId}`، `GET /api/v1/users/{ownerId}/wishlist` یا جزئیات یک آیتم رزروشده را ارسال می‌کند
- **THEN** پاسخ سرور برای تمام آیتم‌های او `isReserved = false`، `reservedByMe = false`، `reservedBy = null` و `reservationDate = null` برمی‌گرداند و رابط کاربری هیچ برچسب یا تاریخ رزرو نمایش نمی‌دهد

#### Scenario: Third-party visitor views another user's reserved item
- **WHEN** کاربر سوم (غیر از مالک و غیر از رزروکننده) پروفایل، لیست یا جزئیات یک آیتم رزروشده را مشاهده می‌کند
- **THEN** پاسخ سرور `isReserved = true` را نشان می‌دهد اما `reservedBy` برابر `null`، `reservedByMe` برابر `false` و `reservationDate` برابر `null` است

#### Scenario: Reserver views their own reserved item
- **WHEN** کاربری که خودش آیتم را رزرو کرده است لیست یا جزئیات آن کادو را مشاهده می‌کند
- **THEN** پاسخ سرور `reservedByMe = true` و مقدار `reservationDate` ثبت‌شده را برمی‌گرداند

### Requirement: My Reserved Gifts List Navigation
کاربر احرازشده SHALL بتواند فهرست کادوهای رزروشده توسط خودش را همراه با `ownerId`، `ownerName` و `targetDate` از مسیر `GET /api/v1/profile/reserved` و خلاصه پروفایل دریافت کرده و به صفحه جزئیات همان کادو هدایت شود.

#### Scenario: User views reserved gifts summary
- **WHEN** کاربر درخواست `GET /api/v1/profile/reserved` را ارسال می‌کند
- **THEN** فهرست رزروهای فعال او همراه با `ownerId`، `ownerName` و `targetDate` برای نمایش تاریخ و لینک مستقیم به جزئیات آیتم برگردانده می‌شود

## ADDED Requirements

### Requirement: Gift Reservation Target Date Selection and Update
هنگام رزرو یک کادو، کاربر MUST یک تاریخ هدف از امروز (به وقت تهران) تا حداکثر یک سال آینده (`today + 1 year`) انتخاب کند و بتواند تا پیش از انقضای رزرو، آن تاریخ را در بازه مجاز ویرایش نماید.

#### Scenario: Visitor reserves an item with an out-of-range or missing target date
- **WHEN** کاربر بدون ارسال `targetDate` یا با تاریخی قبل از امروز یا بیش از یک سال آینده درخواست رزرو ارسال کند
- **THEN** سرور درخواست را با کد `400 Bad Request` و پیام خطای فارسی رد می‌کند

#### Scenario: Reserver updates the target date of their active reservation
- **WHEN** رزروکننده فعال یک آیتم با تاریخ معتبر جدید درخواست به‌روزرسانی رزرو ارسال کند
- **THEN** تاریخ `TargetDate` همان رزرو در پایگاه داده به‌روزرسانی شده و مقدار جدید `reservationDate` برگردانده می‌شود

### Requirement: Single Active Reservation Per Target Profile
هر کاربر احرازشده MUST در تمام ویش‌لیست‌های یک صاحب پروفایل (`followers` و `close_friends`) هم‌زمان حداکثر یک رزرو فعال داشته باشد.

#### Scenario: Visitor already has an active reservation on the target profile
- **WHEN** کاربر در لیست کادوی فرد B یک آیتم را رزرو کرده باشد و تلاش کند آیتم دومی از همان پروفایل فرد B (در همان لیست یا لیست دیگر او) رزرو کند
- **THEN** سرور درخواست را با کد `409 Conflict` و پیام فارسی مبنی بر وجود رزرو فعال قبلی روی همین پروفایل رد می‌کند
