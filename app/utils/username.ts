export function normalizeUsername(input: string): string {
  return input.trim().toLowerCase();
}

export function validateInstagramUsername(input: string): string | null {
  const value = normalizeUsername(input);
  if (!value) {
    return 'نام کاربری الزامی است.';
  }
  if (value.length < 3 || value.length > 30) {
    return 'نام کاربری باید بین ۳ تا ۳۰ کاراکتر باشد.';
  }
  if (!/^[a-z0-9._]+$/.test(value)) {
    return 'نام کاربری فقط می‌تواند شامل حروف انگلیسی، اعداد، نقطه (.) و آندرلاین (_) باشد (بدون حروف فارسی یا فاصله).';
  }
  if (value.startsWith('.') || value.endsWith('.')) {
    return 'نام کاربری نمی‌تواند با نقطه شروع یا تمام شود.';
  }
  if (/^\d/.test(value)) {
    return 'نام کاربری نمی‌تواند با عدد شروع شود.';
  }
  if (value.includes('..')) {
    return 'نام کاربری نمی‌تواند شامل دو نقطه پشت سر هم باشد.';
  }
  if (!/[a-z]/.test(value)) {
    return 'نام کاربری باید حداقل شامل یک حرف انگلیسی باشد.';
  }
  return null;
}
