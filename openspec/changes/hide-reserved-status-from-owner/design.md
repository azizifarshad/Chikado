# Design

## Context

در پیاده‌سازی فعلی:
- `WishlistService.MapItem` و `UserProfileService.BuildWishlistPreviewItems` مقدار واقعی `isReserved` را هم به مالک و هم به بازدیدکنندگان برمی‌گردانند.
- کامپوننت‌های فرانت‌اند (`ProfileView.vue`، `WishlistListView.vue`، `WishlistItemView.vue`) بر اساس `item.isReserved` برچسب «رزرو شده» را برای مالک نیز رندر می‌کنند.

برای برآورده‌کردن انگیزه تغییر (`proposal.md`)، نباید فقط پنهان‌سازی در UI انجام شود، چون درخواست‌های شبکه در مرورگر یا API همچنان `isReserved: true` را به مالک لو می‌دهند.

## Goals / Non-Goals

**Goals:**
- حذف کامل سیگنال `isReserved` در خروجی‌های API برای مالک پروفایل/لیست کادو.
- افزودن محافظ سمت کلاینت (`!isOwner`) در کامپوننت‌های پروفایل و لیست کادو.
- حفظ کامل رفتار فعلی رزرو و `isReserved` برای سایر کاربران مجاز و صفحه `رزرو شده توسط من` (`/api/v1/profile/reserved`).

**Non-Goals:**
- تغییر مدل پایگاه داده یا منطق ثبت/لغو رزرو در `GiftReservation`.
- ممانعت از رزرو هم‌زمان توسط نفر دوم (همچنان با قید یکتایی دیتابیس و `409 Conflict` جلوگیری می‌شود).

## Decisions

- **اجبار در سمت سرور به عنوان منبع حقیقت:** در `UserProfileService.BuildWishlistPreviewItems(wishlist, isOwner)` هنگامی که `isOwner` برابر `true` است مقدار `IsReserved` همیشه `false` برگردانده می‌شود و در `WishlistService.MapItem(item, isOwner, requesterId)` نیز `isReserved = !isOwner && activeReservation is not null` محاسبه می‌گردد.
  - *جایگزین بررسی‌شده:* پنهان‌سازی صرف در فرانت‌اند (`v-if="!isOwner"`). رد شد زیرا از طریق Network Tab یا فراخوانی مستقیم API قابل دورزدن بود.
- **حفظ محافظ `!isOwner` در UI:** در `ProfileView.vue`، `WishlistListView.vue` و `WishlistItemView.vue` شرط نمایش برچسب رزرو به `!isOwner` محدود می‌شود و بلوک برچسب اختصاصی مالک در `WishlistItemView.vue` حذف می‌گردد.

## Risks / Trade-offs

- [ابهام کاربر هنگام حذف یا ویرایش آیتم رزروشده توسط مالک] → رفتار حذف/ویرایش آیتم توسط مالک تغییری نمی‌کند و رزرو مرتبط با آیتم طبق قوانین فعلی دیتابیس (`Cascade`) پاک می‌شود؛ هیچ سیگنال غیرمستقیمی از رزرو نباید هنگام حذف یا ویرایش به مالک داده شود.
