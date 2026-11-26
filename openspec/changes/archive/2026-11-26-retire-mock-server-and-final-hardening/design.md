# Design

## Context

به عنوان گام پایانی نقشه راه، `Chikado.Api` باید هنگام استقرار با `docker compose up` به‌صورت خودکار جداول و Seed اولیه را آماده کند و فایل‌های ماک قدیمی در `server/` حذف شوند.

## Goals / Non-Goals

**Goals:**
- اجرای `db.Database.MigrateAsync()` و `SystemCalendarSeeder.SeedAsync(db)` در یک `AsyncServiceScope` پیش از `app.Run()` (با شرط `!app.Environment.IsEnvironment("Testing")`).
- حذف کامل `server/utils/storage.ts` و ماک‌های `server/api/*` (بجز محتوای ایستا `/api/about`).

**Non-Goals:**
- تغییر در منطق دامنه‌های پیاده‌سازی‌شده در Changeهای ۱ تا ۶.
