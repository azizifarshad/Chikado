# wishlist-reservations Specification

## Purpose

این قابلیت مدیریت آیتم‌های ویش‌لیست، آپلود تصویر هدیه، علاقه‌مندی‌ها و رزرو تک‌نفره هدایا را همراه با مخفی نگه داشتن هویت رزروکننده از صاحب ویش‌لیست در سمت سرور فراهم می‌کند.

## Requirements

### Requirement: Server-Side Reserver Identity Privacy
سرور MUST هنگام بازگرداندن لیست یا جزئیات ویش‌لیست به صاحب لیست، هویت رزروکننده (`reservedBy` و `reservedByMe`) را حذف کند و تنها وضعیت کلی رزروشدن (`isReserved`) را نشان دهد.

#### Scenario: Wishlist owner fetches their own wishlist
- **WHEN** صاحب ویش‌لیست درخواست `GET /api/v1/users/{ownerId}/wishlist` یا جزئیات یک آیتم رزروشده را ارسال می‌کند
- **THEN** پاسخ سرور `isReserved = true` را برمی‌گرداند اما `reservedBy` خالی/حذف‌شده است

### Requirement: Single-Reserver Atomic Gift Reservation
سیستم MUST اجازه دهد هر آیتم ویش‌لیست در یک زمان تنها توسط یک کاربر دیگر رزرو شود و رزرو توسط صاحب آیتم یا رزرو هم‌زمان توسط نفر دوم را رد کند.

#### Scenario: Owner attempts to reserve their own item
- **WHEN** صاحب ویش‌لیست درخواست رزرو روی آیتم خودش ارسال می‌کند
- **THEN** سیستم درخواست را با کد `400 Bad Request` رد می‌کند

#### Scenario: Second user attempts to reserve an already reserved item
- **WHEN** کاربر دومی تلاش می‌کند آیتمی را رزرو کند که هم‌اکنون رزرو فعال دارد
- **THEN** سیستم درخواست را با کد `409 Conflict` رد می‌کند

### Requirement: Wishlist Item CRUD and Image Upload
کاربر احرازشده SHALL بتواند آیتم جدید با تصویر واقعی به ویش‌لیست خود اضافه کند و آیتم‌های خود را ویرایش یا حذف نماید.

#### Scenario: Unauthorized user attempts to modify another user's wishlist item
- **WHEN** کاربری تلاش می‌کند آیتم متعلق به کاربر دیگر را ویرایش یا حذف کند
- **THEN** سیستم درخواست را با کد `403 Forbidden` رد می‌کند
