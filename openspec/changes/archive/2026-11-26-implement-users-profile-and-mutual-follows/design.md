# Design

## Context

بر اساس `ADR-004` و `ADR-005`، این تغییر لایه فایل‌استوریج محلی و سرویس پروفایل/فالو را اضافه می‌کند و صفحه مفقود `/profile/edit` را می‌سازد.

## Goals / Non-Goals

**Goals:**
- تعریف `IFileStorageService` با متد `SaveImageAsync(Stream, string originalFileName, string contentType, string folder, CancellationToken)` و اعتبارسنجی امضای فایل (Magic Bytes برای JPEG/PNG/WebP/GIF) و سقف ۱۰ مگابایت.
- سرو فایل‌های ذخیره‌شده در `Storage:LocalPath` از مسیر `/uploads` با `UseStaticFiles`.
- تفکیک `ProfileEndpoints` (`/api/v1/profile`) و `UsersEndpoints` (`/api/v1/users`).
- پشتیبانی از `follow: bool?` در `POST /api/v1/users/{id}/follow` (برای رفع ناهماهنگی قبلی `useUsers.setFollow(id, follow)`).

**Non-Goals:**
- پیاده‌سازی ویش‌لیست و رزروها (در Change 5 انجام می‌شود).
