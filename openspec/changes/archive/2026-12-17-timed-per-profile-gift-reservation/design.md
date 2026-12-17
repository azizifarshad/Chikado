# Design: Timed Per-Profile Gift Reservation & Two-Day Follow-Up

## Overview

این طراحی جریان رزرو هدیه را از حالت نامحدود و بدون تاریخ به رزرو زمان‌دار با محدودیت یک آیتم به ازای هر پروفایل و چرخه پیگیری خودکار ۲ روز پس از تاریخ هدف تبدیل می‌کند.

## Architecture Decisions

1. **Database & Concurrency (`GiftReservation`)**
   - `ReservationStatus` مقدار `Expired = 3` را می‌پذیرد تا سابقه رزروهای منقضی‌شده و پاسخ‌های طرفین برای پیگیری باقی بماند، در حالی که قیدهای یکتایی جزئی فقط روی `status = 'Active'` اعمال می‌شوند.
   - ستون `OwnerId` مستقیماً روی `GiftReservation` نگهداری می‌شود تا قید یکتایی جزئی `(OwnerId, ReserverId) WHERE status = 'Active'` در سطح PostgreSQL از ثبت هم‌زمان دو رزرو توسط یک کاربر در یک پروفایل جلوگیری کند.
   - در `WishlistService.SetReserveAsync` هنگام رخ دادن `PostgresException` با کد `23505`، نام قید (`ConstraintName`) بررسی می‌شود تا بین تداخل «آیتم قبلاً توسط دیگری رزرو شده» و «شما قبلاً در این پروفایل کادویی رزرو کرده‌اید» پیام خطای دقیق برگردانده شود.

2. **Target Date Validation & Timezone Consistency**
   - تاریخ امروز در سرور با منطقه زمانی `Asia/Tehran` (`ReminderScheduleSelector.ToTehranDateTime`) محاسبه می‌شود و تاریخ مجاز در بازه `[todayTehran, todayTehran.AddYears(1)]` اعتبارسنجی می‌گردد.
   - در فرانت‌اند نیز `app/utils/jalali.ts` تاریخ امروز تهران را با `Intl.DateTimeFormat('en-CA', { timeZone: 'Asia/Tehran' })` استخراج می‌کند و دقیقاً معادل `+1 year` با clamp روز کبیسه محاسبه می‌شود تا ناسازگاری بین کلاینت و سرور پیش نیاید.
   - هنگام ویرایش تاریخ توسط رزروکننده فعلی، همان ردیف `GiftReservation` بدون از دست رفتن قفل به‌روزرسانی می‌شود.

3. **Background Expiration & Privacy-Preserving Notifications (`ReservationFollowUpJob`)**
   - یک جاب دوره‌ای Hangfire (`ReservationFollowUpJob`) هر ۵ دقیقه اجرا می‌شود و رزروهای `Active` با شرط `TargetDate <= todayTehran.AddDays(-2)` را می‌یابد.
   - در روز دقیق `TargetDate + 2 days` (در حالت اجرای واقعی بدون override)، جاب تا فرا رسیدن زمان زمان‌بندی‌شده تهران در `ReminderScheduleSelector` (`12:30-14:30`, `18:00-19:00`, `20:00-21:00`) صبر می‌کند و برای روزهای پس از آن (`todayTehran > TargetDate + 2 days`) بلافاصله جبران (catch-up) انجام می‌دهد.
   - هنگام انقضا (`Status = Expired`, `FollowUpSentAt = utcNow`):
     - برای رزروکننده: `Notification` با `ActionKind = "reservation_reserver_followup"` و `ActorUserId = owner.Id` (پرسش: آیا کادو را برایش خریدی؟).
     - برای صاحب کادو: `Notification` با `ActionKind = "reservation_owner_followup"` و `ActorUserId = null` (پرسش: آیا این کادو را گرفتی؟). در `NotificationService` نیز هنگام نگاشت DTO، کاربر مرتبط با `reservation_owner_followup` همیشه `null` نگه‌داشته می‌شود.
   - پس از `SaveChangesAsync`، رویداد SSE (`notifications.updated`) و پیام Web Push برای هر دو کاربر ارسال می‌شود.

4. **Interactive Follow-Up Response & Cleanup**
   - اندپوینت `POST /api/v1/notifications/{id:guid}/reservation-response` پاسخ `"yes"` یا `"no"` را تنها برای گیرنده اعلان و یک بار (`409 Conflict` در تکرار) ثبت می‌کند.
   - اگر پاسخ مالک `"yes"` باشد و `GiftItemId` همچنان موجود باشد، آیتم از طریق مسیر استاندارد حذف آیتم در `IWishlistService` (بدون تکرار منطق پاک‌سازی تصویر) حذف می‌شود؛ حذف آیتم رزروهای وابسته را آبشاری پاک کرده و `GiftItemId` / `ReservationId` روی اعلان به دلیل `OnDelete(DeleteBehavior.SetNull)` برابر `null` می‌شوند تا سابقه اعلان پاسخ‌داده‌شده در فید کاربر باقی بماند.
   - اگر پاسخ رزروکننده `"yes"` باشد و وضعیت رزرو `Expired` باشد، به `Purchased` تغییر می‌یابد ولی آیتم از لیست صاحب کادو حذف نمی‌شود تا پیش از دریافت هدیه، غافلگیری یا اطلاعات رزرو فاش نشود.

5. **Frontend UX**
   - `JalaliDatePicker` و `JalaliDateField` با propهای اختیاری `minDate` و `maxDate` توسعه می‌یابند و روزهای خارج از بازه به‌صورت غیرقابل انتخاب نمایش داده می‌شوند.
   - در `WishlistItemView.vue` هنگام رزرو و ویرایش تاریخ، مودال انتخاب تاریخ نمایش داده می‌شود و در `profile/reserved.vue` و `ProfileView.vue` تاریخ شمسی هدف نمایش داده می‌شود.
   - در `app/pages/notifications/index.vue` کارت‌های دارای `actionKind` پیگیری رزرو (در هر دو بخش جدید و قبلی)، دکمه‌های «بله، خریدم / نه، نخریدم» یا «بله، گرفتم / نه، نگرفتم» را نمایش می‌دهند و پس از ثبت پاسخ، نتیجه را به‌صورت خوانا نمایش می‌دهند.
