# Spec Delta

## ADDED Requirements

### Requirement: Blurred Locked Wishlist Preview for Non-Followers
هنگامی که کاربر احرازشده پروفایل کاربر دیگری را بدون رابطه دنبال‌کردن تاییدشده (`isFollowing = false`) مشاهده می‌کند و مالک دست‌کم یک کادو در لیست کادوی دنبال‌کنندگان دارد، سرور MUST پرچم `hasLockedWishlist = true` را بدون افشای عنوان، تصویر، شناسه یا تعداد کادوها برگرداند و رابط کاربری MUST بخش «لیست کادو» را به‌صورت تماماً بلر، مات و کلیک‌ناپذیر با کارت‌های ساختگی و پیام قفل نمایش دهد.

#### Scenario: Non-follower visits a profile that has followers wishlist items
- **WHEN** کاربر غیرفالوئر پروفایل مالکی با حداقل یک آیتم در لیست `followers` را درخواست می‌کند
- **THEN** پاسخ `GET /api/v1/users/{id}` مقدار `hasLockedWishlist = true` و آرایه‌های خالی `wishlist = []` و `wishlists = []` برمی‌گرداند و رابط کاربری کارت‌های مات و کلیک‌ناپذیر زیر عنوان کلی «لیست کادو» با پیام قفل نمایش می‌دهد

#### Scenario: Non-follower visits a profile with no followers wishlist items
- **WHEN** کاربر غیرفالوئر پروفایل مالکی بدون هیچ آیتم در لیست `followers` را درخواست می‌کند
- **THEN** پاسخ سرور `hasLockedWishlist = false` برمی‌گرداند و رابط کاربری باکس قفل خصوصی فعلی را بدون کارت‌های بلر نمایش می‌دهد

#### Scenario: Close-friends items alone do not expose locked wishlist indicator
- **WHEN** مالک فقط در لیست `close_friends` آیتم داشته باشد و در لیست `followers` هیچ آیتمی نداشته باشد
- **THEN** سرور برای بازدیدکننده غیرمجاز مقدار `hasLockedWishlist = false` برمی‌گرداند تا وجود لیست دوستان ویژه فاش نشود
