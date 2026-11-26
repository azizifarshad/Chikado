# database-schema Specification

## Purpose

این قابلیت اسکیمای نرمال‌سازی‌شده PostgreSQL و لایه دسترسی EF Core را برای نگهداری پایدار کاربران، روابط دنبال‌کردن، ویش‌لیست‌ها، رزروهای تک‌نفره هدیه، مخاطبین، مناسبت‌های تقویم و اعلان‌ها فراهم می‌کند.

## Requirements

### Requirement: Normalized User Identity and Mandatory Fields
پایگاه داده SHALL جدول کاربران را با یکتایی `Username` و `PhoneNumber` و نگهداری اجباری `PasswordHash`، `BirthDate`، `Role` و وضعیت `IsPhoneVerified` ذخیره کند.

#### Scenario: Duplicate username or phone number is rejected
- **WHEN** دو رکورد کاربر با `Username` یا `PhoneNumber` تکراری در پایگاه داده درج می‌شوند
- **THEN** پایگاه داده با خطای نقض قید یکتایی (Unique Constraint Violation) از ثبت رکورد تکراری جلوگیری می‌کند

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
سیستم MUST از طریق EF Core Migration تمام جداول را ایجاد کرده و مناسبت‌های دائمی سیستم (مانند نوروز) را بدون ایجاد داده تکراری در پایگاه داده Seed کند.

#### Scenario: Applying migrations on a clean PostgreSQL database
- **WHEN** Migration اولیه و Seed روی یک دیتابیس PostgreSQL خالی اجرا می‌شوند
- **THEN** تمام جداول و ایندکس‌ها ساخته می‌شوند و مناسبت‌های دائمی سیستم با `Source = System` درج می‌گردند
