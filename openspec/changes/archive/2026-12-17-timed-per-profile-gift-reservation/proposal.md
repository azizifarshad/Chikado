# Change: Timed Per-Profile Gift Reservation & Two-Day Follow-Up

## Why

در جریان فعلی چیکادو، رزرو کادو بدون تاریخ مقصد ثبت می‌شود و یک کاربر می‌تواند هم‌زمان چند کادو در یک پروفایل را بدون محدودیت و بدون زمان انقضا قفل کند. این رفتار باعث قفل ماندن طولانی کادوها و نبود پیگیری پس از موعد اهدای هدیه می‌شود.

نیاز جدید سیستم عبارت است از:
1. هنگام رزرو هر کادو، کاربر باید تاریخ هدف (تا حداکثر یک سال آینده) را مشخص کند و بتواند آن را مشاهده یا ویرایش نماید.
2. هر کاربر در هر پروفایل (در مجموع لیست‌های `followers` و `close_friends` آن کاربر) هم‌زمان حداکثر یک رزرو فعال می‌تواند داشته باشد.
3. دو روز پس از تاریخ انتخاب‌شده (`TargetDate + 2 days`)، رزرو به صورت خودکار منقضی/پاک شود تا آیتم و ظرفیت رزرو دوباره آزاد شوند، و هم‌زمان دو اعلان تعاملی برای رزروکننده («آیا کادو را خریدی یا نه؟») و صاحب ویش‌لیست («آیا کادو را گرفتی یا نه؟» با حفظ کامل محرمانگی هویت رزروکننده) ارسال شود.

## What Changes

- **Database Schema (`database-schema`)**:
  - افزودن وضعیت `Expired` به `ReservationStatus`.
  - افزودن ستون‌های `OwnerId`، `TargetDate`، `FollowUpSentAt`، `ReserverConfirmedPurchase` و `OwnerConfirmedReceipt` به جدول `gift_reservations`.
  - افزودن قید یکتایی جزئی (Partial Unique Index) روی `(OwnerId, ReserverId)` برای ردیف‌های `Active` جهت تضمین حداکثر یک رزرو فعال به ازای هر کاربر در هر پروفایل.
  - افزودن ستون‌های `ReservationId`، `ActionKind` و `ActionResponse` به جدول `notifications` برای پیگیری و ثبت پاسخ تعاملی بله/خیر.
- **Wishlist Reservations (`wishlist-reservations`)**:
  - اجباری‌سازی `TargetDate` در بازه «امروز به وقت تهران تا ۱ سال آینده» هنگام ثبت یا ویرایش تاریخ رزرو.
  - محدودیت حداکثر یک رزرو فعال به ازای هر رزروکننده در هر پروفایل هدف (هر دو لیست دنبال‌کنندگان و دوستان ویژه) با خطای `409 Conflict` و پیام فارسی راهنما.
  - نمایش و امکان ویرایش تاریخ رزرو برای خود رزروکننده در صفحه جزئیات کادو و فهرست «رزروشده‌ها»، در حالی که تاریخ و وضعیت رزرو همچنان کاملاً از صاحب ویش‌لیست مخفی می‌ماند.
- **Notifications & Scheduled Follow-Up (`calendar-contacts-notifications`)**:
  - افزودن جاب دوره‌ای Hangfire (`ReservationFollowUpJob`) برای منقضی‌کردن رزروهای فعال وقتی `todayTehran >= TargetDate.AddDays(2)` در بازه‌های مجاز وقت تهران (با پشتیبانی catch-up) و ارسال اعلان‌های `Gift` همراه با SSE و Web Push.
  - تضمین محرمانگی کامل در اعلان صاحب کادو (`ActorUserId = null` و بدون ارسال اطلاعات رزروکننده).
  - افزودن اندپوینت و رابط کاربری برای پاسخ تعاملی بله/خیر روی کارت‌های اعلان؛ در صورت پاسخ «بله، گرفتم» از سوی صاحب لیست، آیتم از ویش‌لیست حذف و تصویر بدون ارجاع آن پاک‌سازی می‌شود و در صورت «نه» یا پاسخ رزروکننده، نتیجه بدون آسیب به محرمانگی ثبت می‌گردد.

## Capabilities

### Modified Capabilities
- `database-schema`: قید یکتایی رزرو در سطح `(OwnerId, ReserverId)`، تاریخ هدف رزرو، وضعیت `Expired` و فیلدهای تعاملی اعلان.
- `wishlist-reservations`: دریافت و ویرایش تاریخ رزرو تا یک سال آینده و محدودیت یک آیتم در هر پروفایل.
- `calendar-contacts-notifications`: جاب انقضا و پیگیری ۲ روز پس از تاریخ رزرو، اعلان دوطرفه با حفظ محرمانگی و ثبت پاسخ بله/خیر با حذف خودکار کادوی دریافت‌شده.

## Impact

- **Backend**: `Chikado.Domain`, `Chikado.Application`, `Chikado.Infrastructure` (EF Migration, `WishlistService`, `UserProfileService`, `NotificationService`, `ReservationFollowUpJob`), `Chikado.Api` (`WishlistEndpoints`, `CalendarContactsNotificationsEndpoints`, `Program.cs`), `Chikado.UnitTests`, `Chikado.IntegrationTests`.
- **Frontend**: `shared/types/*`, `app/utils/jalali.ts`, `JalaliDatePicker.vue`, `JalaliDateField.vue`, `useWishlist.ts`, `useNotifications.ts`, `WishlistItemView.vue`, `app/pages/users/[id]/wishlist/[itemId].vue`, `app/pages/profile/reserved.vue`, `app/components/profile/ProfileView.vue`, `app/pages/notifications/index.vue`.
