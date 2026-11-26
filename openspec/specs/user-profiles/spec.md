# user-profiles Specification

## Purpose

این قابلیت مدیریت پروفایل کاربر، ویرایش مشخصات و تصویر پروفایل/کاور، جستجوی کاربران و مدیریت دنبال کردن با تشخیص دنبال‌شدگان متقابل (Mutual Follow) را فراهم می‌کند.

## Requirements

### Requirement: Authenticated User Profile Retrieval and Editing
کاربر احرازشده SHALL بتواند اطلاعات پروفایل خود را دریافت کرده، فیلدهای مجاز (`Name`, `Bio`, `BirthDate`) را ویرایش کند و آواتار یا کاور جدید آپلود نماید.

#### Scenario: Updating profile details
- **WHEN** کاربر احرازشده درخواست `PATCH /api/v1/profile` با `name` و `bio` معتبر ارسال می‌کند
- **THEN** اطلاعات کاربر در پایگاه داده به‌روزرسانی شده و پروفایل جدید برگردانده می‌شود

#### Scenario: Uploading invalid file type or oversized image
- **WHEN** کاربر فایلی غیرتصویری یا بزرگ‌تر از ۱۰ مگابایت برای آواتار یا کاور ارسال می‌کند
- **THEN** سیستم درخواست را با کد `400 Bad Request` رد کرده و فایلی روی دیسک ذخیره نمی‌کند

### Requirement: User Search and Mutual Follow Tracking
سیستم MUST امکان جستجوی کاربران تاییدشده بر اساس نام یا نام کاربری و تغییر وضعیت دنبال کردن را فراهم کرده و وضعیت دنبال‌شدن متقابل (`isMutualFollow`) را گزارش دهد.

#### Scenario: Mutual follow status becomes true when both users follow each other
- **WHEN** کاربر A کاربر B را دنبال می‌کند در حالی که کاربر B از قبل کاربر A را دنبال کرده است
- **THEN** وضعیت `isFollowing` و `isMutualFollow` هر دو `true` برگردانده می‌شوند

#### Scenario: Self-follow is rejected
- **WHEN** کاربر تلاش می‌کند خودش را دنبال کند
- **THEN** سیستم درخواست را با کد `400 Bad Request` رد می‌کند
