# admin-panel Specification

## Purpose

این قابلیت پنل مدیریت ایزوله چیکادو (`admin` target) را برای احراز هویت اختصاصی مدیران، مشاهده آمار و روابط کاربران، ویرایش حساب‌ها و حذف امن کاربران با حفاظت از مدیران اصلی فراهم می‌کند.

## Requirements

### Requirement: Isolated Admin Subdomain Target and Authorization Policy
سیستم MUST پنل مدیریت را به‌صورت یک بیلد و خروجی ایزوله (`NUXT_APP_TARGET=admin`) ارائه دهد که فقط مسیرهای مدیریت (`/`, `/login`) را رندر کرده، فایل‌های PWA و ایندکس موتورهای جستجو را مسدود نماید و دسترسی به اندپوینت‌های `/api/v1/admin/*` را منحصراً به کاربران با نقش `Admin` محدود کند.

#### Scenario: Non-admin user attempts to log in or access admin panel
- **WHEN** یک کاربر عادی (غیر از نقش `Admin`) تلاش می‌کند از طریق `POST /api/v1/admin/auth/login` وارد شود یا به `/api/v1/admin/users` درخواست بفرستد
- **THEN** بک‌اند درخواست را با کد وضعیت `403 Forbidden` رد می‌کند و فرانت‌اند ادمین نشست غیرمدیر را پاک کرده و به `/login` هدایت می‌نماید

#### Scenario: Admin link is shown in web application for administrators
- **WHEN** یک کاربر با نقش `Admin` در اپلیکیشن اصلی وب وارد حساب خود می‌شود
- **THEN** دکمه دسترسی سریع به نشانی پنل مدیریت (`adminUrl`) در نوار بالای اپلیکیشن وب برای او نمایش داده می‌شود

### Requirement: Admin User Directory and Relations Inspection
مدیر احرازشده SHALL بتواند فهرست تمام کاربران را همراه با تعداد مخاطبین، دنبال‌کنندگان و دنبال‌شوندگان مشاهده و جستجو کند و جزئیات روابط یک کاربر (`contacts`, `followers`, `following`) را بررسی نماید.

#### Scenario: Admin inspects a user's relations
- **WHEN** مدیر درخواست `GET /api/v1/admin/users/{id}/relations` را برای یک کاربر موجود ارسال می‌کند
- **THEN** سیستم فهرست مخاطبین، دنبال‌کنندگان تاییدشده و دنبال‌شوندگان تاییدشده آن کاربر را برمی‌گرداند

### Requirement: Admin User Editing and Deletion Safeguards
مدیر احرازشده MUST بتواند اطلاعات کاربر (`name`, `username`, `phoneNumber`, `birthDate`, `gender`, `bio`, `role`, `isPhoneVerified`, `newPassword`) را ویرایش کرده یا کاربر را حذف کند، اما سیستم باید از حذف خودکار مدیر جاری، حذف یا تنزل نقش مدیران اصلی تعیین‌شده (`AdminIdentity`) و حذف یا تنزل آخرین مدیر سیستم جلوگیری کند.

#### Scenario: Admin updates user role, verification, or password
- **WHEN** مدیر از طریق `PATCH /api/v1/admin/users/{id}` نقش کاربر را تنزل می‌دهد، وضعیت تایید شماره را لغو می‌کند یا گذرواژه جدید تنظیم می‌کند
- **THEN** تمام Refresh Tokenهای فعال آن کاربر ابطال می‌شوند تا نشست‌های قبلی او منقضی شوند

#### Scenario: Admin attempts to delete self, designated admin, or last admin
- **WHEN** مدیر تلاش می‌کند حساب خودش، یکی از مدیران اصلی سیستم (`AdminIdentity`) یا آخرین مدیر سیستم را حذف کند
- **THEN** سیستم درخواست را با کد وضعیت `400 Bad Request` رد می‌کند

#### Scenario: Admin deletes a regular user account
- **WHEN** مدیر یک کاربر عادی را از طریق `DELETE /api/v1/admin/users/{id}` حذف می‌کند
- **THEN** رکورد کاربر از پایگاه داده حذف شده و فایل‌های آپلودشده مرتبط با آواتار، کاور و تصاویر لیست کادوی او از دیسک پاک می‌شوند
