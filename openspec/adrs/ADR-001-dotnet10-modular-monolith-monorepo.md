# ADR-001: معماری بک‌اند مجزا با ASP.NET Core (.NET 10) در قالب Monorepo

- **وضعیت:** تاییدشده (Accepted)
- **تاریخ:** 2026-11-25
- **ماژول‌های مرتبط:** `backend/`, `app/`, `server/`, `openspec/`

## زمینه (Context)
پروژه Chikado در حال حاضر یک پروتوتایپ Nuxt 4 است که منطق و داده‌های ماک آن درون `server/utils/storage.ts` (`DataStore`) و `server/api/` نگهداری می‌شوند.

## صورت مسئله (Problem Statement)
برای تبدیل پروژه به یک محصول تولیدی پایدار، امن و مقیاس‌پذیر (و پشتیبانی از کلاینت‌های آتی مانند اپلیکیشن موبایل)، نیاز به یک بک‌اند واقعی و مستقل از لایه UI داریم.

## گزینه‌های بررسی‌شده
1. **Modular Monolith درون Nuxt 4 / Nitro:** توسعه سریع‌تر با اشتراک مستقیم TypeScript، اما محدود به اکوسیستم Nitro/Node.js.
2. **بک‌اند مجزا با ASP.NET Core Web API (.NET 10) در قالب Monorepo:** جداسازی کامل دامنه بک‌اند با کارایی بالای .NET 10 و حفظ هماهنگی یکپارچه در یک مخزن Git.
3. **Polyrepo (مخازن جداگانه):** جداسازی فیزیکی مخازن، اما افزایش پیچیدگی همگام‌سازی OpenSpec و قراردادهای API.

## رویکرد انتخاب‌شده
**ASP.NET Core Web API (.NET 10)** با معماری **Modular Monolith (Clean Architecture)** در پوشه `backend/` درون همین مخزن (**Monorepo**) در کنار فرانت‌اند Nuxt 4 و پوشه مشترک `openspec/`.

## مزایا و معایب
- **مزایا:** کارایی و تایپ‌سیفتی بالای .NET 10، جداسازی تمیز دامنه‌ها، هم‌زمانی تغییرات فرانت‌اند و بک‌اند در یک PR، و مدیریت متمرکز OpenSpec و Docker Compose.
- **معایب:** نیاز به همگام‌سازی قراردادهای API بین C# و TypeScript (از طریق OpenAPI / Swagger Codegen).

## پیامدها (Consequences)
- اندپوینت‌های ماک در `server/api/` و `server/utils/storage.ts` به صورت تدریجی بازنشسته می‌شوند.
- Nuxt 4 به عنوان لایه SSR Frontend (و در صورت نیاز BFF سبک) به API دات‌نت ۱۰ متصل می‌شود.
