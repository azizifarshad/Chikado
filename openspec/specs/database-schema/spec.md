# database-schema Specification

## Purpose

این قابلیت اسکیمای نرمال‌سازی‌شده PostgreSQL و لایه دسترسی EF Core را برای نگهداری پایدار کاربران، روابط دنبال‌کردن، ویش‌لیست‌ها، رزروهای تک‌نفره هدیه، مخاطبین، مناسبت‌های تقویم و اعلان‌ها فراهم می‌کند.

## Requirements

### Requirement: Normalized User Identity and Mandatory Fields
پایگاه داده SHALL جدول کاربران را با یکتایی `Username` و `PhoneNumber` و نگهداری اجباری `PasswordHash`، `BirthDate`، `Gender`، `Role` و وضعیت `IsPhoneVerified` ذخیره کند و همچنین زمان جایگزینی توکن (`ReplacedAt`) را در `RefreshTokens` برای چرخش امن نشست ثبت نماید.

#### Scenario: Duplicate username or phone number is rejected
- **WHEN** دو رکورد کاربر با `Username` یا `PhoneNumber` تکراری در پایگاه داده درج می‌شوند
- **THEN** پایگاه داده با خطای نقض قید یکتایی (Unique Constraint Violation) از ثبت رکورد تکراری جلوگیری می‌کند

#### Scenario: User gender and refresh token replacement timestamp are persisted
- **WHEN** کاربر با مقدار جنسیت (`Gender`) ذخیره شده یا Refresh Token او چرخش پیدا می‌کند
- **THEN** جنسیت کاربر و فیلد `ReplacedAt` روی توکن جایگزین‌شده به‌صورت پایدار در PostgreSQL نگهداری می‌شوند

### Requirement: Single Active Gift Reservation Per Wishlist Item
پایگاه داده MUST تضمین کند که هر آیتم ویش‌لیست در یک زمان حداکثر یک رزرو فعال دارد (بدون رزرو گروهی).

#### Scenario: Concurrent reservation attempt on the same wishlist item
- **WHEN** دو تراکنش هم‌زمان قصد ثبت رزرو برای یک `WishlistItemId` واحد را دارند
- **THEN** تنها یک رزرو ثبت می‌شود و تراکنش دوم به دلیل قید یکتایی روی `WishlistItemId` رد می‌شود

### Requirement: Mutual Follow and Contact Relationships
پایگاه داده SHALL روابط دنبال‌کردن (`UserFollow`) و مخاطبین (`Contact`) را با جلوگیری از دنبال‌کردن تکراری ذخیره کند تا امکان استخراج دنبال‌شدگان متقابل (Mutual Follow) برای تقویم تولدها وجود داشته باشد.

#### Scenario: Duplicate follow relationship is prevented
- **WHEN** یک کاربر تلاش می‌کند همان کاربر مقصد را دو بار دنبال کند
- **THEN** قید یکتایی مرکب روی `(FollowerId, FolloweeId)` از ثبت ردیف تکراری جلوگیری می‌کند

### Requirement: Initial Database Migration and System Calendar Seed
سیستم MUST از طریق EF Core Migration تمام جداول را ایجاد کرده، مناسبت‌های دائمی سیستم (مانند نوروز) را بدون ایجاد داده تکراری در پایگاه داده Seed کند و مدیران اصلی تعیین‌شده سیستم (`SystemAdminSeeder`) را هنگام راه‌اندازی ارتقا دهد.

#### Scenario: Applying migrations on a clean PostgreSQL database
- **WHEN** Migrationهای EF Core و Seederها روی یک دیتابیس PostgreSQL خالی اجرا می‌شوند
- **THEN** تمام جداول و ایندکس‌ها ساخته می‌شوند و مناسبت‌های دائمی سیستم با `Source = System` درج می‌گردند

#### Scenario: Designated admin accounts are promoted idempotently
- **WHEN** Seeder مدیران روی دیتابیس اجرا می‌شود و حساب مدیران اصلی تعیین‌شده در دیتابیس وجود دارد
- **THEN** نقش آن حساب‌ها بدون خطا یا تکرار به `Admin` تنظیم می‌شود

### Requirement: Dual Wishlist Visibility, Allowed Viewers, and Favorites Schema
پایگاه داده SHALL موجودیت‌های `Wishlist` (با سطح دسترسی `Followers` یا `CloseFriends` و یکتایی روی `(OwnerId, Visibility)` برای هر کاربر)، `WishlistAllowedViewer` (با یکتایی روی `(WishlistId, ViewerUserId)`) و `WishlistFavorite` (با یکتایی روی `(UserId, WishlistItemId)`) را نگهداری کند.

#### Scenario: One wishlist per visibility per owner
- **WHEN** برای یک کاربر و یک سطح دسترسی (`Followers` یا `CloseFriends`) بیش از یک لیست کادو درج شود
- **THEN** قید یکتایی مرکب `(OwnerId, Visibility)` در پایگاه داده از ثبت لیست تکراری جلوگیری می‌کند

#### Scenario: Main wishlist optional public visibility flag
- **WHEN** لیست کادوی کاربر در جدول `wishlists` ذخیره می‌شود
- **THEN** ستون `is_public` (بولی با مقدار پیش‌فرض `false`) وضعیت عمومی/خصوصی بودن لیست را نگهداری می‌کند

### Requirement: Web Push Subscriptions and Deduplicated Reminder Persistence
پایگاه داده MUST جداول `PushSubscriptions` (با یکتایی روی `Endpoint`) و `SentReminders` (با یکتایی روی `(RecipientUserId, DedupeKey)`) و فیلدهای `ReminderGroupKey` و `IsReminderMuted` در جدول `Notifications` را برای جلوگیری از ارسال یادآوری تکراری و پشتیبانی از سکوت کردن یادآوری‌ها نگهداری کند.

#### Scenario: Duplicate reminder marker is prevented at database level
- **WHEN** دو رکورد `SentReminder` با `RecipientUserId` و `DedupeKey` یکسان درج می‌شوند
- **THEN** قید یکتایی مرکب در پایگاه داده از ثبت ردیف تکراری جلوگیری می‌کند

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

### Requirement: Private User Feedback and Admin Reply Persistence
پایگاه داده SHALL جداول `feedbacks` (متن بازخورد، آرایه تصاویر `text[]` و ارجاع آبشاری به `users`) و `feedback_replies` (پاسخ‌های مدیر با ارجاع آبشاری به `feedbacks` و رفتار `SetNull` برای `admin_user_id`) را نگهداری کند.

#### Scenario: Deleting a feedback cascades to replies
- **WHEN** یک ردیف از جدول `feedbacks` حذف می‌شود
- **THEN** تمامی پاسخ‌های مرتبط در جدول `feedback_replies` به‌صورت آبشاری حذف می‌شوند
