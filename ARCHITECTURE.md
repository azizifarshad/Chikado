# معماری جدید پروژه چیکادو (Nuxt 4 Architecture & Migration Guide)

این مستند معماری، ساختار پوشه‌بندی، مدل داده، سیستم Mock Data و فرآیند افزودن صفحات و اندپوینت‌های جدید را در چارچوب رسمی **Nuxt 4** شرح می‌دهد.

---

## ۱. ساختار پوشه‌بندی Nuxt 4 (Directory Structure)

پروژه به صورت کامل به ساختار استاندارد و رسمی Nuxt 4 مهاجرت کرده است:

```text
chikado-fun/
├── app/                        # کد کلاینت و برنامه (Nuxt 4 Application Root)
│   ├── app.vue                 # کامپوننت ریشه برنامه (شامل تم و لایه‌ها)
│   ├── assets/                 # دارایی‌های استاتیک فرانت‌اند (CSS, Tailwind)
│   │   └── css/style.css
│   ├── components/             # کامپوننت‌های رابط کاربری (Auto-imported)
│   │   ├── AddWishlistItemModal.vue
│   │   ├── BottomNav.vue
│   │   ├── JalaliDatePicker.vue
│   │   ├── contacts/
│   │   │   └── ContactSheet.vue
│   │   ├── profile/
│   │   │   └── ProfileView.vue
│   │   └── wishlist/
│   │       ├── WishlistItemView.vue
│   │       └── WishlistListView.vue
│   ├── composables/            # Composableهای سمت کاربر (Auto-imported)
│   │   ├── useContacts.ts
│   │   ├── useGoBack.ts
│   │   ├── useNotifications.ts
│   │   ├── useNotify.ts
│   │   ├── useTheme.ts
│   │   ├── useUsers.ts
│   │   └── useWishlist.ts
│   ├── layouts/                # لایه‌های صفحه
│   │   └── default.vue         # لایه پیش‌فرض استاندارد
│   ├── pages/                  # مسیرهای صفحات (File-based Routing)
│   │   ├── index.vue           # پروفایل شخصی صاحب حساب
│   │   ├── about.vue           # درباره ما و ویژگی‌های پلتفرم
│   │   ├── calendar.vue        # تقویم شمسی و مناسبت‌ها
│   │   ├── login.vue           # فرم ورود
│   │   ├── register.vue        # فرم ثبت‌نام
│   │   ├── forget.vue          # فراموشی گذرواژه
│   │   ├── contacts/
│   │   │   └── index.vue       # مدیریت مخاطبین و جستجوی کاربران
│   │   ├── notifications/
│   │   │   └── index.vue       # مرکز اعلان‌ها با فیلتر تب‌ها
│   │   ├── profile/
│   │   │   ├── index.vue       # ریدایرکت به /
│   │   │   ├── reserved.vue    # کادوهای رزرو شده توسط من
│   │   │   └── wishlist/
│   │   │       ├── index.vue   # ویش‌لیست شخصی کامل
│   │   │       └── [itemId].vue# جزئیات کادوی شخصی
│   │   └── users/
│   │       └── [id]/
│   │           ├── index.vue   # پروفایل کاربر دیگر (با دکمه فالو)
│   │           └── wishlist/
│   │               ├── index.vue   # ویش‌لیست کاربر دیگر
│   │               └── [itemId].vue# جزئیات کادو و دکمه رزرو
│   └── utils/                  # ابزارهای کلاینت
│       ├── format.ts           # فرمت اعداد و قیمت به فارسی
│       └── jalali.ts           # ابزارهای محاسباتی تقویم جلالی
│
├── server/                     # سمت سرور (Nitro Server Engine)
│   ├── api/                    # اندپوینت‌های RESTful
│   │   ├── about/
│   │   │   └── index.get.ts    # GET /api/about
│   │   ├── auth/
│   │   │   ├── login.post.ts   # POST /api/auth/login
│   │   │   ├── register.post.ts# POST /api/auth/register
│   │   │   └── forget-password.post.ts # POST /api/auth/forget-password
│   │   ├── calendar/
│   │   │   └── events/
│   │   │       ├── index.get.ts    # GET /api/calendar/events
│   │   │       ├── index.post.ts   # POST /api/calendar/events
│   │   │       ├── [id].put.ts     # PUT /api/calendar/events/:id
│   │   │       └── [id].delete.ts  # DELETE /api/calendar/events/:id
│   │   ├── contacts/
│   │   │   ├── index.get.ts    # GET /api/contacts
│   │   │   ├── index.post.ts   # POST /api/contacts
│   │   │   ├── [id].patch.ts   # PATCH /api/contacts/:id
│   │   │   └── [id].delete.ts  # DELETE /api/contacts/:id
│   │   ├── notifications/
│   │   │   ├── index.get.ts    # GET /api/notifications
│   │   │   ├── index.delete.ts # DELETE /api/notifications
│   │   │   ├── mark-all-read.post.ts # POST /api/notifications/mark-all-read
│   │   │   ├── [id].delete.ts  # DELETE /api/notifications/:id
│   │   │   └── [id]/read.patch.ts # PATCH /api/notifications/:id/read
│   │   ├── profile/
│   │   │   ├── index.get.ts    # GET /api/profile
│   │   │   └── reserved.get.ts # GET /api/profile/reserved
│   │   └── users/
│   │       ├── search.get.ts   # GET /api/users/search?q=
│   │       └── [id]/
│   │           ├── index.get.ts    # GET /api/users/:id
│   │           ├── follow.post.ts  # POST /api/users/:id/follow
│   │           └── wishlist/
│   │               ├── index.get.ts    # GET /api/users/:id/wishlist
│   │               ├── index.post.ts   # POST /api/users/:id/wishlist
│   │               └── [itemId]/
│   │                   ├── index.get.ts    # GET /api/users/:id/wishlist/:itemId
│   │                   ├── reserve.post.ts # POST /api/users/:id/wishlist/:itemId/reserve
│   │                   └── favorite.post.ts# POST /api/users/:id/wishlist/:itemId/favorite
│   ├── data/                   # ماک دیتای اولیه سرور (Centralized Seed Data)
│   │   ├── about.ts
│   │   ├── calendarEvents.ts
│   │   ├── contacts.ts
│   │   ├── notifications.ts
│   │   ├── reserved.ts
│   │   ├── users.ts
│   │   └── wishlists.ts
│   └── utils/
│       └── storage.ts          # مدیریت حافظه و State داخلی سمت سرور
│
├── shared/                     # پوشه اشتراکی Nuxt 4 (Shared Client & Server)
│   └── types/                  # تایپ‌ها و اینترفیس‌های مشترک و بدون any
│       ├── about.ts
│       ├── auth.ts
│       ├── calendar.ts
│       ├── contact.ts
│       ├── index.ts
│       ├── notification.ts
│       ├── user.ts
│       └── wishlist.ts
│
├── public/                     # فایل‌های استاتیک عمومی (تصاویر، فونت‌ها، آیکون‌ها)
├── nuxt.config.ts              # پیکربندی رسمی با future.compatibilityVersion: 4
└── tsconfig.json
```

---

## ۲. تایپ‌های مشترک (Strict TypeScript Contracts)

تمام تایپ‌ها به صورت مشترک در `shared/types/` قرار دارند:

| نام تایپ | توضیحات |
| :--- | :--- |
| `ProfileUser` | اطلاعات کامل کاربر همراه با آواتار، کاور، دنبال‌کننده‌ها و وضعیت فالو |
| `HeaderUser` | داده‌های نمایش هدر پروفایل (من یا کاربر دیگر) |
| `ProfileResponse` | خروجی `GET /api/profile` شامل اطلاعات کاربر، پیش‌نمایش ویش‌لیست و رزروها |
| `WishlistEntry` | آیتم ویش‌لیست شامل عنوان، قیمت (تومان)، برند، رنگ‌ها، سایز و اطلاعات رزرو |
| `WishlistData` | پکیج کامل ویش‌لیست شامل مشخصات صاحب لیست و آیتم‌ها |
| `CalendarEvent` | مناسبت تقویم با تاریخ شمسی (`jy`, `jm`, `jd`)، تکرار سالانه، سال‌های مستثنی و منبع (`admin` / `user`) |
| `Contact` | مشخصات مخاطب در دفترچه مخاطبین همراه نام قابل ویرایش |
| `NotificationItem` | اعلان سیستم با نوع‌های `event`, `gift`, `follow`, `system` |
| `AboutPageData` | محتوای صفحه درباره ما شامل ویژگی‌ها و چشم‌انداز پلتفرم |
| `AuthResponse` | پاسخ استاندارد عملیات احراز هویت |

---

## ۳. اندپوینت‌های API سرور (Server API Endpoints)

| متد | مسیر اندپوینت | خروجی تایپ‌شده | عملکرد |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/profile` | `ProfileResponse` | دریافت اطلاعات پروفایل جاری کاربر لاگین‌شده |
| `GET` | `/api/profile/reserved` | `ReservedItem[]` | کادوهایی که کاربر لاگین‌شده برای دیگران رزرو کرده است |
| `GET` | `/api/users/:id` | `ProfileUser` | دریافت پروفایل عمومی کاربر با شناسه `:id` |
| `GET` | `/api/users/search?q=` | `ProfileUser[]` | جستجوی کاربران بر اساس نام یا نام کاربری |
| `POST` | `/api/users/:id/follow` | `{ isFollowing: boolean; followers: number }` | تغییر وضعیت دنبال کردن کاربر |
| `GET` | `/api/users/:id/wishlist` | `WishlistData` | دریافت ویش‌لیست یک کاربر |
| `POST` | `/api/users/:id/wishlist` | `WishlistEntry` | افزودن کادوی جدید به ویش‌لیست |
| `GET` | `/api/users/:id/wishlist/:itemId` | `WishlistItemDetailResponse` | دریافت جزئیات یک کادو |
| `POST` | `/api/users/:id/wishlist/:itemId/reserve` | `{ reservedByMe: boolean }` | تغییر وضعیت رزرو مخفیانه کادو |
| `POST` | `/api/users/:id/wishlist/:itemId/favorite`| `{ isFavorite: boolean }` | افزودن/حذف از علاقه‌مندی‌ها |
| `GET` | `/api/contacts` | `Contact[]` | دریافت فهرست مخاطبین |
| `POST` | `/api/contacts` | `Contact` | افزودن کاربر به مخاطبین |
| `PATCH`| `/api/contacts/:id` | `Contact` | ویرایش نام نمایشی مخاطب |
| `DELETE`| `/api/contacts/:id` | `{ success: boolean }` | حذف مخاطب |
| `GET` | `/api/calendar/events` | `CalendarEvent[]` | دریافت مناسبت‌های تقویم |
| `POST` | `/api/calendar/events` | `CalendarEvent` | ایجاد مناسبت شخصی جدید |
| `PUT` | `/api/calendar/events/:id` | `CalendarEvent` | ویرایش مناسبت |
| `DELETE`| `/api/calendar/events/:id` | `{ success: boolean }` | حذف مناسبت (یا حذف یک سال خاص) |
| `GET` | `/api/notifications` | `NotificationItem[]` | دریافت لیست اعلان‌ها |
| `PATCH`| `/api/notifications/:id/read` | `{ success: boolean }` | خوانده شدن یک اعلان |
| `POST` | `/api/notifications/mark-all-read` | `{ success: boolean }` | خوانده شدن همه اعلان‌ها |
| `DELETE`| `/api/notifications/:id` | `{ success: boolean }` | حذف یک اعلان |
| `DELETE`| `/api/notifications` | `{ success: boolean }` | پاک کردن همه اعلان‌ها |
| `GET` | `/api/about` | `AboutPageData` | دریافت اطلاعات صفحه درباره ما |
| `POST` | `/api/auth/login` | `AuthResponse` | ورود به حساب کاربری |
| `POST` | `/api/auth/register` | `AuthResponse` | ثبت‌نام کاربر جدید |
| `POST` | `/api/auth/forget-password` | `AuthResponse` | ارسال کد بازیابی رمز عبور |

---

## ۴. نحوه افزودن داده ماک جدید (How to Add Mock Data)

داده‌های ماک سرور در مسیر `server/data/` تفکیک شده‌اند. برای مثال، برای افزودن یک کاربر یا کادوی جدید:

1. به فایل مربوطه در `server/data/users.ts` یا `server/data/wishlists.ts` بروید.
2. آبجکت جدید را مطابق اینترفیس TypeScript مربوطه در `shared/types/` اضافه کنید.
3. کلاس `DataStore` در `server/utils/storage.ts` به طور خودکار داده‌ها را بارگذاری کرده و عملیات خواندن/نوشتن موقت را در حافظه مدیریت می‌کند.

---

## ۵. نحوه ایجاد صفحه جدید و اتصال به API (How to Create a Page)

برای افزودن یک صفحه جدید به پروژه:

1. فایل صفحه را در `app/pages/` بسازید (برای مثال: `app/pages/orders/index.vue`).
2. تایپ پاسخ را در `shared/types/` تعریف کنید.
3. اندپوینت سرور را در `server/api/` پیاده‌سازی کنید (مثلاً `server/api/orders/index.get.ts`).
4. داده‌ها را در صفحه با متد استاندارد `useFetch` دریافت کنید:
   ```vue
   <script setup lang="ts">
   import type { OrderItem } from '~~/shared/types';

   const { data: orders, status, error, refresh } = await useFetch<OrderItem[]>('/api/orders');
   </script>

   <template>
     <div v-if="status === 'pending'">در حال بارگذاری...</div>
     <div v-else-if="error">خطا در دریافت سفارش‌ها</div>
     <div v-else-if="orders">
       <!-- رندر لیست سفارش‌ها -->
     </div>
   </template>
   ```
