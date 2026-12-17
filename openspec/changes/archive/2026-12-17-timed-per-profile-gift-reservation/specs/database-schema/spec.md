# Spec Delta

## ADDED Requirements

### Requirement: Single Active Gift Reservation Per Owner Profile
پایگاه داده MUST تضمین کند هر رزروکننده در یک زمان حداکثر یک رزرو با وضعیت `Active` روی تمام آیتم‌های متعلق به یک صاحب پروفایل (`OwnerId`) داشته باشد.

#### Scenario: Concurrent second reservation by same reserver on same profile is rejected
- **WHEN** یک کاربر هم‌زمان دو رزرو `Active` برای دو آیتم متعلق به یک `OwnerId` ثبت کند
- **THEN** تنها اولین رزرو ثبت می‌شود و تراکنش دوم به دلیل قید یکتایی جزئی روی `(OwnerId, ReserverId)` با خطای نقض یکتایی رد می‌گردد

### Requirement: Reservation Target Date, Expiration, and Interactive Notification Fields
پایگاه داده MUST فیلدهای `OwnerId`، `TargetDate`، `FollowUpSentAt`، `ReserverConfirmedPurchase` و `OwnerConfirmedReceipt` به همراه وضعیت `Expired` در `gift_reservations` و فیلدهای `ReservationId`، `ActionKind` و `ActionResponse` در `notifications` (با رفتار `SetNull` هنگام حذف رزرو یا آیتم) را نگهداری کند.

#### Scenario: Deleting a gift item preserves follow-up notification history
- **WHEN** یک آیتم ویش‌لیست پس از ثبت اعلان پیگیری حذف شود
- **THEN** ردیف رزرو آبشاری حذف شده و فیلدهای `GiftItemId` و `ReservationId` در جدول اعلان‌ها به‌صورت `NULL` تنظیم می‌شوند بدون آن‌که رکورد اعلان حذف شود
