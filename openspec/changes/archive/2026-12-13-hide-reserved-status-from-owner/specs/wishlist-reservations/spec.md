# Spec Delta

## MODIFIED Requirements

### Requirement: Server-Side Reserver Identity Privacy
سرور MUST هنگام بازگرداندن پروفایل، لیست کادو یا جزئیات کادو به صاحب لیست، هم هویت رزروکننده (`reservedBy = null`, `reservedByMe = false`) و هم وضعیت رزروشدن (`isReserved = false`) را به‌صورت کامل در سمت سرور مخفی نگه دارد تا صاحب لیست نتواند بفهمد کدام کادویش رزرو شده است؛ و هم‌زمان برای بازدیدکنندگان غیرمالک مجاز، تنها وضعیت کلی رزروشدن (`isReserved`) و پرچم اختصاصی کاربر جاری (`reservedByMe`) را بدون افشای هویت رزروکننده (`reservedBy = null`) برگرداند.

#### Scenario: Wishlist owner fetches their own wishlist
- **WHEN** صاحب لیست کادو درخواست `GET /api/v1/profile`، `GET /api/v1/users/{ownerId}`، `GET /api/v1/users/{ownerId}/wishlist` یا جزئیات یک آیتم رزروشده را ارسال می‌کند
- **THEN** پاسخ سرور برای تمام آیتم‌های او `isReserved = false`، `reservedByMe = false` و `reservedBy = null` برمی‌گرداند و رابط کاربری هیچ برچسب «رزرو شده» نمایش نمی‌دهد

#### Scenario: Third-party visitor views another user's reserved item
- **WHEN** کاربر سوم (غیر از مالک و غیر از رزروکننده) پروفایل، لیست یا جزئیات یک آیتم رزروشده را مشاهده می‌کند
- **THEN** پاسخ سرور `isReserved = true` را نشان می‌دهد اما `reservedBy` برابر `null` و `reservedByMe` برابر `false` است
