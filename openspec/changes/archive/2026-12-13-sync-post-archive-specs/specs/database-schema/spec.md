# Spec Delta

## MODIFIED Requirements

### Requirement: Normalized User Identity and Mandatory Fields
پایگاه داده SHALL جدول کاربران را با یکتایی `Username` و `PhoneNumber` و نگهداری اجباری `PasswordHash`، `BirthDate`، `Gender`، `Role` و وضعیت `IsPhoneVerified` ذخیره کند و همچنین زمان جایگزینی توکن (`ReplacedAt`) را در `RefreshTokens` برای چرخش امن نشست ثبت نماید.

#### Scenario: Duplicate username or phone number is rejected
- **WHEN** دو رکورد کاربر با `Username` یا `PhoneNumber` تکراری در پایگاه داده درج می‌شوند
- **THEN** پایگاه داده با خطای نقض قید یکتایی (Unique Constraint Violation) از ثبت رکورد تکراری جلوگیری می‌کند

#### Scenario: User gender and refresh token replacement timestamp are persisted
- **WHEN** کاربر با مقدار جنسیت (`Gender`) ذخیره شده یا Refresh Token او چرخش پیدا می‌کند
- **THEN** جنسیت کاربر و فیلد `ReplacedAt` روی توکن جایگزین‌شده به‌صورت پایدار در PostgreSQL نگهداری می‌شوند

### Requirement: Initial Database Migration and System Calendar Seed
سیستم MUST از طریق EF Core Migration تمام جداول را ایجاد کرده، مناسبت‌های دائمی سیستم (مانند نوروز) را بدون ایجاد داده تکراری در پایگاه داده Seed کند و مدیران اصلی تعیین‌شده سیستم (`SystemAdminSeeder`) را هنگام راه‌اندازی ارتقا دهد.

#### Scenario: Applying migrations on a clean PostgreSQL database
- **WHEN** Migrationهای EF Core و Seederها روی یک دیتابیس PostgreSQL خالی اجرا می‌شوند
- **THEN** تمام جداول و ایندکس‌ها ساخته می‌شوند و مناسبت‌های دائمی سیستم با `Source = System` درج می‌گردند

#### Scenario: Designated admin accounts are promoted idempotently
- **WHEN** Seeder مدیران روی دیتابیس اجرا می‌شود و حساب مدیران اصلی تعیین‌شده در دیتابیس وجود دارد
- **THEN** نقش آن حساب‌ها بدون خطا یا تکرار به `Admin` تنظیم می‌شود

## ADDED Requirements

### Requirement: Dual Wishlist Visibility, Allowed Viewers, and Favorites Schema
پایگاه داده SHALL موجودیت‌های `Wishlist` (با سطح دسترسی `Followers` یا `CloseFriends` و یکتایی روی `(OwnerId, Visibility)` برای هر کاربر)، `WishlistAllowedViewer` (با یکتایی روی `(WishlistId, ViewerUserId)`) و `WishlistFavorite` (با یکتایی روی `(UserId, WishlistItemId)`) را نگهداری کند.

#### Scenario: One wishlist per visibility per owner
- **WHEN** برای یک کاربر و یک سطح دسترسی (`Followers` یا `CloseFriends`) بیش از یک لیست کادو درج شود
- **THEN** قید یکتایی مرکب `(OwnerId, Visibility)` در پایگاه داده از ثبت لیست تکراری جلوگیری می‌کند

### Requirement: Web Push Subscriptions and Deduplicated Reminder Persistence
پایگاه داده MUST جداول `PushSubscriptions` (با یکتایی روی `Endpoint`) و `SentReminders` (با یکتایی روی `(RecipientUserId, DedupeKey)`) و فیلدهای `ReminderGroupKey` و `IsReminderMuted` در جدول `Notifications` را برای جلوگیری از ارسال یادآوری تکراری و پشتیبانی از سکوت کردن یادآوری‌ها نگهداری کند.

#### Scenario: Duplicate reminder marker is prevented at database level
- **WHEN** دو رکورد `SentReminder` با `RecipientUserId` و `DedupeKey` یکسان درج می‌شوند
- **THEN** قید یکتایی مرکب در پایگاه داده از ثبت ردیف تکراری جلوگیری می‌کند
