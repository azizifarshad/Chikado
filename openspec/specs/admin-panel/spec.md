# admin-panel Specification

## Purpose

این قابلیت پنل مدیریت ایزوله چیکادو (`admin` target) را برای احراز هویت اختصاصی مدیران، مشاهده آمار و روابط کاربران، ویرایش حساب‌ها و حذف امن کاربران با حفاظت از مدیران اصلی فراهم می‌کند.

## Requirements

### Requirement: Isolated Admin Subdomain Target and Authorization Policy
سیستم MUST پنل مدیریت را به‌صورت یک بیلد و خروجی ایزوله (`NUXT_APP_TARGET=admin`) ارائه دهد که فقط مسیرهای مدیریت (`/`, `/login`) را رندر کرده، فایل‌های PWA و موتورهای جستجو را مسدود نماید، دسترسی به `/api/v1/admin/*` را منحصراً به نقش `Admin` محدود کند و در صفحه ورود مدیران رفتار یکپارچه تشخیص نام کاربری/موبایل با افزودن خودکار `0` را رعایت نماید.

#### Scenario: Non-admin user attempts to log in or access admin panel
- **WHEN** یک کاربر عادی (غیر از نقش `Admin`) تلاش می‌کند از طریق `POST /api/v1/admin/auth/login` وارد شود یا به `/api/v1/admin/users` درخواست بفرستد
- **THEN** بک‌اند درخواست را با کد وضعیت `403 Forbidden` رد می‌کند و فرانت‌اند ادمین نشست غیرمدیر را پاک کرده و به `/login` هدایت می‌نماید

#### Scenario: Admin link is shown in web application for administrators
- **WHEN** یک کاربر با نقش `Admin` در اپلیکیشن اصلی وب وارد حساب خود می‌شود
- **THEN** دکمه دسترسی سریع به نشانی پنل مدیریت (`adminUrl`) در نوار بالای اپلیکیشن وب برای او نمایش داده می‌شود

#### Scenario: Admin types mobile number starting with 9 on admin login
- **WHEN** مدیر در فیلد شناسه صفحه ورود ادمین ابتدا رقم `9` را وارد می‌کند
- **THEN** فیلد در حالت شماره موبایل به‌صورت خودکار `09` را تشکیل می‌دهد، در حالی که اگر با حرف انگلیسی شروع شود در حالت نام کاربری باقی می‌ماند

### Requirement: Admin User Directory and Relations Inspection
مدیر احرازشده SHALL بتواند فهرست تمام کاربران را همراه با تعداد مخاطبین، دنبال‌کنندگان و دنبال‌شوندگان مشاهده و جستجو کند و جزئیات روابط یک کاربر (`contacts`, `followers`, `following`) را بررسی نماید.

#### Scenario: Admin inspects a user's relations
- **WHEN** مدیر درخواست `GET /api/v1/admin/users/{id}/relations` را برای یک کاربر موجود ارسال می‌کند
- **THEN** سیستم فهرست مخاطبین، دنبال‌کنندگان تاییدشده و دنبال‌شوندگان تاییدشده آن کاربر را برمی‌گرداند

### Requirement: Admin User Editing and Deletion Safeguards
مدیر احرازشده MUST بتواند اطلاعات کاربر (`name`, `username`, `phoneNumber`, `birthDate`, `gender`, `bio`, `role`, `isPhoneVerified`, `newPassword`) را ویرایش کرده یا کاربر را حذف کند، در فیلد موبایل مودال ویرایش با حفظ اعتبارسنجی `09xxxxxxxxx` و `maxlength="11"` در صورت شروع با `9` به‌صورت خودکار `0` اضافه و فرمت‌های بین‌المللی نرمال‌سازی شوند، و سیستم همچنان از حذف خودکار مدیر جاری، مدیران اصلی (`AdminIdentity`) و آخرین مدیر سیستم جلوگیری کند.

#### Scenario: Admin updates user role, verification, or password
- **WHEN** مدیر از طریق `PATCH /api/v1/admin/users/{id}` نقش کاربر را تنزل می‌دهد، وضعیت تایید شماره را لغو می‌کند یا گذرواژه جدید تنظیم می‌کند
- **THEN** تمام Refresh Tokenهای فعال آن کاربر ابطال می‌شوند تا نشست‌های قبلی او منقضی شوند

#### Scenario: Admin attempts to delete self, designated admin, or last admin
- **WHEN** مدیر تلاش می‌کند حساب خودش، یکی از مدیران اصلی سیستم (`AdminIdentity`) یا آخرین مدیر سیستم را حذف کند
- **THEN** سیستم درخواست را با کد وضعیت `400 Bad Request` رد می‌کند

#### Scenario: Admin deletes a regular user account
- **WHEN** مدیر یک کاربر عادی را از طریق `DELETE /api/v1/admin/users/{id}` حذف می‌کند
- **THEN** رکورد کاربر از پایگاه داده حذف شده و فایل‌های آپلودشده مرتبط با آواتار، کاور و تصاویر لیست کادوی او از دیسک پاک می‌شوند

#### Scenario: Admin enters user phone number without leading zero in edit modal
- **WHEN** مدیر در مودال ویرایش کاربر شماره موبایل را با `9123456789` یا با تایپ `9` وارد می‌کند
- **THEN** مقدار ورودی به‌صورت خودکار به `09123456789` تبدیل شده و پس از ذخیره با اعتبارسنجی `^09\d{9}$` ثبت می‌شود

### Requirement: Private User Feedback Collection, Admin Replies, and Notifications
کاربران عادی احرازشده SHALL بتوانند از طریق دکمه «بازخورد و نظرات» در نوار بالا به `/feedback` رفته، نظر و حداکثر ۴ تصویر پیوست‌شده (آپلودشده در `/uploads/feedback/`) ثبت کنند و در مراجعات بعدی فقط نظرات خود و پاسخ‌های مدیر را ببینند؛ سایر کاربران هیچ دسترسی به نظرات دیگران ندارند. برای کاربران با نقش `Admin`، در نوار بالای سایت اصلی تنها یک دکمه با عنوان «مدیریت» نمایش داده می‌شود که مستقیم به پنل مدیریت (`adminUrl`) می‌رود و داخل پنل مدیریت دو تب کنار هم («مدیریت کاربران» برای نظارت و ویرایش کاربران، و «بازخورد و نظرات» برای مشاهده، پاسخ با اعلان `System`/Realtime/Push به `/feedback` و حذف بازخورد همراه با پاک‌سازی فایل‌های تصویر) در دسترس است.

#### Scenario: Admin sees a single مدیریت button in main header leading to both tabs seamlessly
- **WHEN** کاربر با نقش `Admin` که در سایت اصلی لاگین کرده روی دکمه `مدیریت` کلیک می‌کند
- **THEN** بدون باز کردن تب جدید (در همان تب) و بدون نیاز به لاگین مجدد (به کمک کوکی مشترک `.chikado.fun`) مستقیم وارد پنل مدیریت با دو تب «مدیریت کاربران» و «بازخورد و نظرات» می‌شود و در نوار بالای پنل مدیریت به جای دکمه خروج، دکمه «برو به چیکادو» (بازگشت در همان تب) نمایش داده می‌شود

#### Scenario: Regular user cannot read another user's feedback or perform admin feedback actions
- **WHEN** کاربر عادی B لیست بازخوردها را از `GET /api/v1/feedback` دریافت می‌کند یا قصد پاسخ/حذف بازخورد کاربر A را دارد
- **THEN** فقط بازخوردهای متعلق به خود کاربر B بازگردانده می‌شود و تلاش برای پاسخ یا حذف با `403 Forbidden` رد می‌گردد

#### Scenario: Admin replies to user feedback
- **WHEN** مدیر به بازخورد کاربر پاسخ می‌دهد (`POST /api/v1/feedback/{id}/replies` یا `/api/v1/admin/feedback/{id}/replies`)
- **THEN** پاسخ در تاریخچه همان بازخورد ثبت شده و یک اعلان `System` با `targetUrl = "/feedback"` به همراه Push/Realtime برای نویسنده بازخورد ارسال می‌شود

#### Scenario: Logout moved to profile settings with confirmation dialog
- **WHEN** کاربر احرازشده قصد خروج از حساب کاربری را دارد
- **THEN** دکمه «خروج» از نوار بالای اپلیکیشن وب حذف شده و گزینه «خروج از حساب کاربری» به‌عنوان آخرین گزینه در صفحه تنظیمات پروفایل (`/profile/edit`) همراه با پنجره تایید خروج قرار دارد
