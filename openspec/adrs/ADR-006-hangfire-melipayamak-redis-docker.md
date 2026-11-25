# ADR-006: پردازش پس‌زمینه، پیامک، کش و استقرار کانتینری

- **وضعیت:** تاییدشده (Accepted)
- **تاریخ:** 2026-11-25
- **ماژول‌های مرتبط:** `Infrastructure`, `Notifications`, `Auth`, `DevOps`

## رویکرد انتخاب‌شده
1. **پردازش پس‌زمینه (Background Jobs):** **Hangfire** با ذخیره‌سازی روی PostgreSQL برای جاب‌های زمان‌بندی‌شده (یادآوری خودکار تولد دوستان و مناسبت‌ها، پاک‌سازی توکن‌های منقضی).
2. **سرویس پیامک:** **Melipayamak** پشت اینترفیس `ISmsSender` (به همراه `MockSmsSender` برای محیط توسعه و تست).
3. **کش و محدودیت نرخ درخواست (Caching & Rate Limiting):** **Redis** برای نگهداری کدهای OTP با TTL کوتاه، جلوگیری از اسپم پیامک (Rate Limiting) و کش سبک.
4. **لاگینگ و استقرار:** **Serilog** برای Structured Logging و **Docker Compose** شامل سرویس‌های `frontend`, `backend`, `postgres`, `redis`.

## پیامدها (Consequences)
- تنظیمات تمام سرویس‌ها از طریق Environment Variables و `.env.example` مدیریت می‌شود و هیچ Secretای در مخزن قرار نمی‌گیرد.
