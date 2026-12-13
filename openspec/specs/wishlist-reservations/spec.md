# wishlist-reservations Specification

## Purpose

این قابلیت مدیریت آیتم‌های ویش‌لیست، آپلود تصویر هدیه، علاقه‌مندی‌ها و رزرو تک‌نفره هدایا را همراه با مخفی نگه داشتن هویت رزروکننده از صاحب ویش‌لیست در سمت سرور فراهم می‌کند.

## Requirements

### Requirement: Server-Side Reserver Identity Privacy
سرور MUST هنگام بازگرداندن پروفایل، لیست کادو یا جزئیات کادو به صاحب لیست، هم هویت رزروکننده (`reservedBy = null`, `reservedByMe = false`) و هم وضعیت رزروشدن (`isReserved = false`) را به‌صورت کامل در سمت سرور مخفی نگه دارد تا صاحب لیست نتواند بفهمد کدام کادویش رزرو شده است؛ و هم‌زمان برای بازدیدکنندگان غیرمالک مجاز، تنها وضعیت کلی رزروشدن (`isReserved`) و پرچم اختصاصی کاربر جاری (`reservedByMe`) را بدون افشای هویت رزروکننده (`reservedBy = null`) برگرداند.

#### Scenario: Wishlist owner fetches their own wishlist
- **WHEN** صاحب لیست کادو درخواست `GET /api/v1/profile`، `GET /api/v1/users/{ownerId}`، `GET /api/v1/users/{ownerId}/wishlist` یا جزئیات یک آیتم رزروشده را ارسال می‌کند
- **THEN** پاسخ سرور برای تمام آیتم‌های او `isReserved = false`، `reservedByMe = false` و `reservedBy = null` برمی‌گرداند و رابط کاربری هیچ برچسب «رزرو شده» نمایش نمی‌دهد

#### Scenario: Third-party visitor views another user's reserved item
- **WHEN** کاربر سوم (غیر از مالک و غیر از رزروکننده) پروفایل، لیست یا جزئیات یک آیتم رزروشده را مشاهده می‌کند
- **THEN** پاسخ سرور `isReserved = true` را نشان می‌دهد اما `reservedBy` برابر `null` و `reservedByMe` برابر `false` است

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
کاربر احرازشده SHALL بتواند فهرست کادوهایی را که خودش برای دیگران رزرو کرده است از مسیر `GET /api/v1/profile/reserved` دریافت کرده و از روی پیش‌نمایش هر کادو به صفحه جزئیات همان کادو در لیست کادوی دوستش هدایت شود.

#### Scenario: User views reserved gifts summary
- **WHEN** کاربر درخواست `GET /api/v1/profile/reserved` را ارسال می‌کند
- **THEN** فهرست رزروهای فعال او همراه با `ownerId` و `ownerName` برای لینک مستقیم به جزئیات آیتم برگردانده می‌شود
