# user-profiles Specification

## Purpose

این قابلیت مدیریت پروفایل کاربر، ویرایش مشخصات و تصویر پروفایل/کاور، جستجوی کاربران و مدیریت دنبال کردن با تشخیص دنبال‌شدگان متقابل (Mutual Follow) را فراهم می‌کند.

## Requirements

### Requirement: Authenticated User Profile Retrieval and Editing
کاربر احرازشده SHALL بتواند اطلاعات پروفایل خود را دریافت کرده، فیلدهای مجاز (`Name`, `Username`, `Bio`, `BirthDate`, `Gender`) را ویرایش کند، آواتار یا کاور جدید (با پشتیبانی از برش تصویر و تبدیل HEIC در کلاینت) آپلود نماید و آواتار یا کاور سفارشی خود را حذف کرده تا تصویر پیش‌فرض متناسب با جنسیت (`MALE.webp`, `FEMALE.webp`, `NOT-TO-SAY.webp` یا کاور پیش‌فرض) بازگردانی شود.

#### Scenario: Updating profile details
- **WHEN** کاربر احرازشده درخواست `PATCH /api/v1/profile` با فیلدهای معتبر (`name`, `username`, `bio`, `birthDate`, `gender`) ارسال می‌کند
- **THEN** اطلاعات کاربر در پایگاه داده به‌روزرسانی شده و پروفایل جدید برگردانده می‌شود

#### Scenario: Uploading invalid file type or oversized image
- **WHEN** کاربر فایلی غیرتصویری یا بزرگ‌تر از ۱۰ مگابایت برای آواتار یا کاور ارسال می‌کند
- **THEN** سیستم درخواست را با کد `400 Bad Request` رد کرده و فایلی روی دیسک ذخیره نمی‌کند

#### Scenario: Deleting custom avatar restores gender-based default
- **WHEN** کاربر درخواست `DELETE /api/v1/profile/avatar` یا `DELETE /api/v1/profile/cover` را ارسال می‌کند
- **THEN** فایل آپلودی قبلی از دیسک حذف شده و نشانی آواتار پیش‌فرض متناسب با جنسیت یا کاور پیش‌فرض بازگردانده می‌شود

### Requirement: User Search and Mutual Follow Tracking
سیستم MUST امکان جستجوی کاربران تاییدشده بر اساس تطابق دقیق نام کاربری نرمال‌سازی‌شده، چرخه کامل درخواست دنبال کردن (`Pending`/`Accept`/`Reject`) با اعلان داخلی و بلادرنگ، حذف دنبال‌کننده، محدودیت مشاهده لیست دنبال‌کنندگان و دنبال‌شوندگان به مالک حساب، و تشخیص دنبال‌شدن متقابل (`isMutualFollow`) پس از تایید دوطرفه را فراهم کند.

#### Scenario: Follow request requires acceptance before becoming mutual
- **WHEN** کاربر A درخواست دنبال کردن کاربر B را ارسال می‌کند
- **THEN** وضعیت `followStatus` برابر `"pending"` و `isFollowing` برابر `false` برگردانده می‌شود و اعلان `follow` برای کاربر B ثبت می‌گردد
- **AND WHEN** کاربر B درخواست کاربر A را تایید (`accept`) می‌کند و متقابلاً دنبال کردن دوطرفه تایید می‌شود
- **THEN** وضعیت `isFollowing` و `isMutualFollow` هر دو `true` می‌شوند

#### Scenario: Self-follow is rejected
- **WHEN** کاربر تلاش می‌کند خودش را دنبال کند
- **THEN** سیستم درخواست را با کد `400 Bad Request` رد می‌کند

#### Scenario: Exact username search matches verified accounts
- **WHEN** کاربر عبارتی را با یا بدون `@` در جستجوی کاربران ارسال می‌کند
- **THEN** سیستم فقط کاربر تاییدشده‌ای را برمی‌گرداند که `username` نرمال‌سازی‌شده او دقیقاً برابر عبارت جستجو باشد

#### Scenario: Non-owner requests another user's followers or following list
- **WHEN** کاربری به `GET /api/v1/users/{id}/followers` یا `GET /api/v1/users/{id}/following` برای کاربر دیگری درخواست می‌فرستد
- **THEN** سیستم دسترسی را مسدود کرده و پاسخ `403 Forbidden` برمی‌گرداند

#### Scenario: Owner removes a follower or responds to incoming follow requests
- **WHEN** کاربر درخواست‌های دریافتی (`/api/v1/profile/follow-requests`) و ارسالی (`/api/v1/profile/follow-requests/sent`) را مدیریت کرده یا با `DELETE /api/v1/profile/followers/{followerId}` یک دنبال‌کننده را حذف می‌کند
- **THEN** رابطه دنبال‌کردن در پایگاه داده به‌روزرسانی یا حذف شده و اعلان/رویداد متناظر همگام می‌شود

### Requirement: Profile Invite Link Sharing and Post-Auth Redirect Preservation
اپلیکیشن وب SHALL مودال دعوت و اشتراک‌گذاری لینک پروفایل کاربر را فراهم کند و هنگام هدایت کاربر مهمان از مسیر یک پروفایل یا صفحه محافظت‌شده به `/login` یا `/register`، مسیر مقصد را در پارامتر `redirect` حفظ کرده و پس از ورود به همان مسیر بازگرداند.

#### Scenario: Unauthenticated visitor opens a shared profile link
- **WHEN** کاربر مهمان وارد لینک اشتراک‌گذاری‌شده یک پروفایل می‌شود و سپس لاگین یا ثبت‌نام می‌کند
- **THEN** سیستم پس از اتمام احراز هویت، کاربر را به مسیر پروفایل اولیه برمی‌گرداند

### Requirement: Blurred Locked Wishlist Preview for Non-Followers
هنگامی که کاربر احرازشده پروفایل کاربر دیگری را بدون رابطه دنبال‌کردن تاییدشده (`isFollowing = false`) مشاهده می‌کند و لیست اصلی (`followers`) عمومی نباشد (`isPublic = false`) و مالک دست‌کم یک کادو در لیست کادوی دنبال‌کنندگان دارد، سرور MUST پرچم `hasLockedWishlist = true` را بدون افشای عنوان، تصویر، شناسه یا تعداد کادوها برگرداند و رابط کاربری MUST بخش «لیست کادو» را به‌صورت تماماً بلر، مات و کلیک‌ناپذیر با کارت‌های ساختگی و پیام قفل نمایش دهد.

#### Scenario: Non-follower visits a profile that has private followers wishlist items
- **WHEN** کاربر غیرفالوئر پروفایل مالکی با حداقل یک آیتم در لیست `followers` خصوصی را درخواست می‌کند
- **THEN** پاسخ `GET /api/v1/users/{id}` مقدار `hasLockedWishlist = true` و آرایه‌های خالی `wishlist = []` و `wishlists = []` برمی‌گرداند و رابط کاربری کارت‌های مات و کلیک‌ناپذیر زیر عنوان کلی «لیست کادو» با پیام قفل نمایش می‌دهد

#### Scenario: Non-follower or guest visits a profile whose main wishlist is public
- **WHEN** کاربر غیرفالوئر یا مهمان بدون ورود پروفایل مالکی را درخواست می‌کند که لیست اصلی (`followers`) او `isPublic = true` است
- **THEN** سرور لیست `followers` را با `isPublic = true` و `hasLockedWishlist = false` بازمی‌گرداند (در حالی که پروفایل همچنان بدون دنبال‌کننده‌ها/دنبال‌شوندگان باز باقی می‌ماند) و اگر بازدیدکننده مهمان بدون لاگین باشد مقدار `isReserved` همیشه `false` برگردانده می‌شود

#### Scenario: Non-follower visits a profile with no followers wishlist items
- **WHEN** کاربر غیرفالوئر پروفایل مالکی بدون هیچ آیتم در لیست `followers` را درخواست می‌کند
- **THEN** پاسخ سرور `hasLockedWishlist = false` برمی‌گرداند و رابط کاربری باکس قفل خصوصی فعلی را بدون کارت‌های بلر نمایش می‌دهد

#### Scenario: Close-friends items alone do not expose locked wishlist indicator
- **WHEN** مالک فقط در لیست `close_friends` آیتم داشته باشد و در لیست `followers` هیچ آیتمی نداشته باشد
- **THEN** سرور برای بازدیدکننده غیرمجاز مقدار `hasLockedWishlist = false` برمی‌گرداند تا وجود لیست دوستان ویژه فاش نشود
