# wishlist-reservations Specification

## Purpose

این قابلیت مدیریت آیتم‌های ویش‌لیست، آپلود تصویر هدیه، علاقه‌مندی‌ها و رزرو تک‌نفره هدایا را همراه با مخفی نگه داشتن هویت رزروکننده از صاحب ویش‌لیست در سمت سرور فراهم می‌کند.

## Requirements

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

### Requirement: Single-Reserver Atomic Gift Reservation
سیستم MUST اجازه دهد هر آیتم ویش‌لیست در یک زمان تنها توسط یک کاربر دیگر رزرو شود و رزرو توسط صاحب آیتم یا رزرو هم‌زمان توسط نفر دوم را رد کند.

#### Scenario: Owner attempts to reserve their own item
- **WHEN** صاحب ویش‌لیست درخواست رزرو روی آیتم خودش ارسال می‌کند
- **THEN** سیستم درخواست را با کد `400 Bad Request` رد می‌کند

#### Scenario: Second user attempts to reserve an already reserved item
- **WHEN** کاربر دومی تلاش می‌کند آیتمی را رزرو کند که هم‌اکنون رزرو فعال دارد
- **THEN** سیستم درخواست را با کد `409 Conflict` رد می‌کند

### Requirement: Wishlist Item CRUD and Image Upload
کاربر احرازشده SHALL بتواند آیتم جدید با تصویر واقعی (کراپ‌شده و پشتیبانی‌شده برای HEIC یا تصویر پیش‌فرض WebP چیکادو) به یکی از لیست‌های خود اضافه کند، قیمت را به‌صورت تقریبی و گروه‌بندی‌شده (هزار تومان) وارد نماید، آیتم‌های خود را ویرایش کند، بین لیست‌ها جابه‌جا کند یا حذف نماید، و سرور MUST هنگام تغییر تصویر یا حذف آیتم یا کل لیست، فایل‌های آپلودی بدون ارجاع را از دیسک پاک کند.

#### Scenario: Unauthorized user attempts to modify another user's wishlist item
- **WHEN** کاربری تلاش می‌کند آیتم متعلق به کاربر دیگر را ویرایش یا حذف کند
- **THEN** سیستم درخواست را با کد `403 Forbidden` رد می‌کند

#### Scenario: Deleting or replacing an item image cleans up orphaned files
- **WHEN** مالک یک آیتم تصویر آن را تغییر می‌دهد یا آیتم/لیست را حذف می‌کند و تصویر قبلی دیگر توسط هیچ آیتمی استفاده نمی‌شود
- **THEN** فایل تصویر بلااستفاده از مسیر ذخیره‌سازی محلی حذف می‌شود

### Requirement: Dual Wishlists and Special Friends Access Control
هر کاربر SHALL حداکثر دو لیست کادو با سطوح دسترسی `followers` (لیست کادوی عمومی دنبال‌کنندگان) و `close_friends` (دوستان ویژه) داشته باشد، بتواند عنوان هر لیست را ویرایش کند یا کل لیست را حذف نماید و فهرست کاربران مجاز برای مشاهده لیست `close_friends` را مدیریت کند.

#### Scenario: Visitor without access tries to view close friends wishlist
- **WHEN** کاربری که در فهرست `WishlistAllowedViewer` لیست `close_friends` مالک قرار ندارد درخواست مشاهده آن لیست یا آیتم‌هایش را ارسال می‌کند
- **THEN** سیستم دسترسی را مسدود کرده و کد وضعیت `403 Forbidden` برمی‌گرداند

#### Scenario: Owner manages special friends list and wishlist titles
- **WHEN** مالک با اندپوینت‌های `/api/v1/profile/wishlists/{visibility}` عنوان لیست را تغییر می‌دهد یا با `/api/v1/profile/wishlists/close-friends/{viewerId}` کاربر تاییدشده‌ای را اضافه یا حذف می‌کند
- **THEN** تغییرات دسترسی و عنوان در پایگاه داده ذخیره شده و در مشاهده لیست اعمال می‌شود

### Requirement: My Reserved Gifts List Navigation
کاربر احرازشده SHALL بتواند فهرست کادوهای رزروشده توسط خودش را همراه با `ownerId`، `ownerName` و `targetDate` از مسیر `GET /api/v1/profile/reserved` و خلاصه پروفایل دریافت کرده و به صفحه جزئیات همان کادو هدایت شود.

#### Scenario: User views reserved gifts summary
- **WHEN** کاربر درخواست `GET /api/v1/profile/reserved` را ارسال می‌کند
- **THEN** فهرست رزروهای فعال او همراه با `ownerId`، `ownerName` و `targetDate` برای نمایش تاریخ و لینک مستقیم به جزئیات آیتم برگردانده می‌شود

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

### Requirement: Public Main Wishlist Opt-In with Private Close Friends
مالک حساب SHALL بتواند از طریق `PATCH /api/v1/profile/wishlists/followers/privacy` تنها لیست کادوی اصلی (`followers`) را بین حالت خصوصی (`isPublic = false`، پیش‌فرض) و عمومی (`isPublic = true`) تغییر دهد، در حالی که لیست `close_friends` همیشه خصوصی می‌ماند (`400 Bad Request` در صورت تلاش برای عمومی کردن).

#### Scenario: Guest or non-follower views a public main wishlist
- **WHEN** لیست اصلی مالک `isPublic = true` باشد و مهمان بدون لاگین یا کاربر غیرفالوئر `/users/{id}`، `/users/{id}/wishlist` یا `/users/{id}/wishlist/{itemId}` را باز کند
- **THEN** مشاهده لیست و جزئیات کادو مجاز است (`200 OK`)؛ کاربران غیرفالوئر لاگین‌شده می‌توانند هدایا را رزرو کنند، اما برای مهمان بدون ورود وضعیت `isReserved` مخفی (`false`) می‌ماند و با زدن «رزرو» به صفحه ورود (`/login?redirect=...`) هدایت می‌شوند
