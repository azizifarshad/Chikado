# Change: Non-Follower Blurred Wishlist Preview

## Why

وقتی کاربری وارد پروفایل شخص دیگری می‌شود که او را دنبال نکرده (یا درخواست فالو هنوز تایید نشده است)، اگر کاربر هدف لیست کادو داشته باشد، بهتر است بازدیدکننده متوجه وجود لیست کادو شود اما محتوای واقعی آن به‌هیچ‌وجه قابل مشاهده یا دسترسی نباشد.

## What Changes

- **User Profiles (`user-profiles`)**:
  - افزودن فیلد بولی `hasLockedWishlist` به `UserProfileDto` و `ProfileUser` / `HeaderUser`.
  - سرور برای بازدیدکنندگان غیرمالک که `isFollowing = false` است، اگر مالک دست‌کم یک آیتم در لیست کادوی `followers` داشته باشد، `hasLockedWishlist = true` برمی‌گرداند ولی همچنان `wishlist = []`، `wishlists = []` و `wishlistCount = 0` را حفظ می‌کند تا هیچ عنوان، تصویر، شناسه یا تعداد واقعی آیتمی از شبکه نشت نکند.
  - اگر کاربر هیچ کادویی نداشته باشد (`hasLockedWishlist = false`)، باکس قفل فعلی «لیست کادو خصوصی است / در انتظار تایید» نمایش داده می‌شود.
  - در `ProfileView.vue` وقتی `hasLockedWishlist = true` باشد، بخش لیست کادو با عنوان کلی «لیست کادو» و کارت‌های تماماً بلر و مات‌شده ساختگی (Placeholder) غیرقابل کلیک و لایه قفل و راهنمای دنبال کردن نمایش داده می‌شود.

## Capabilities

### Modified Capabilities
- `user-profiles`: نمایش امن پیش‌نمایش مات و غیرقابل دسترسی برای پروفایل‌های دارای لیست کادو جهت بازدیدکنندگان غیرفالوئر.

## Impact

- **Backend**: `UserProfileContracts.cs`, `UserProfileService.cs`, `WishlistIntegrationTests.cs` / `UserProfileIntegrationTests.cs`
- **Frontend**: `shared/types/user.ts`, `app/components/profile/ProfileView.vue`
