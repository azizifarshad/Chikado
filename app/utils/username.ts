export function toEnglishDigits(input: string): string {
  return input
    .replace(/[۰-۹]/g, (d) => String(d.charCodeAt(0) - 0x06f0))
    .replace(/[٠-٩]/g, (d) => String(d.charCodeAt(0) - 0x0660));
}

export function sanitizeLoginIdentifierInput(input: string): string {
  const normalized = toEnglishDigits(input);
  if (/^\s*\d/.test(normalized)) {
    return normalized.replace(/\D+/g, '').slice(0, 11);
  }
  return normalized;
}

export function normalizeUsername(input: string): string {
  return input.trim().toLowerCase();
}

export type LoginIdentifierMode = 'empty' | 'phone' | 'username' | 'invalid';

export interface LoginIdentifierAnalysis {
  mode: LoginIdentifierMode;
  normalized: string;
  label: string;
  liveError: string | null;
  submitError: string | null;
}

export function analyzeLoginIdentifier(input: string): LoginIdentifierAnalysis {
  const normalized = toEnglishDigits(input).trim();
  if (!normalized) {
    return {
      mode: 'empty',
      normalized: '',
      label: 'نام کاربری یا شماره موبایل',
      liveError: null,
      submitError: 'لطفاً نام کاربری یا شماره موبایل خود را وارد کنید.',
    };
  }

  if (/^\d/.test(normalized)) {
    const hasNonDigits = !/^\d+$/.test(normalized);
    const tooLong = normalized.length > 11;
    let liveError: string | null = null;
    if (hasNonDigits) {
      liveError = 'شماره موبایل فقط باید شامل اعداد باشد.';
    } else if (tooLong) {
      liveError = 'شماره موبایل نمی‌تواند بیشتر از ۱۱ رقم باشد.';
    }

    const submitError =
      liveError ??
      (!/^09\d{9}$/.test(normalized)
        ? 'شماره موبایل معتبر ۱۱ رقمی (شروع با 09) وارد کنید.'
        : null);

    return {
      mode: 'phone',
      normalized,
      label: 'شماره موبایل',
      liveError,
      submitError,
    };
  }

  if (/^[a-zA-Z_]/.test(normalized)) {
    const validChars = /^[a-zA-Z0-9._]+$/.test(normalized);
    const liveError = validChars
      ? null
      : 'نام کاربری فقط می‌تواند شامل حروف انگلیسی، اعداد، نقطه (.) و آندرلاین (_) باشد.';

    return {
      mode: 'username',
      normalized: normalized.toLowerCase(),
      label: 'نام کاربری',
      liveError,
      submitError:
        liveError ??
        (normalized.length < 3 ? 'نام کاربری باید حداقل ۳ کاراکتر باشد.' : null),
    };
  }

  const invalidError =
    'فقط می‌توانید شماره موبایل (با اعداد و حداکثر ۱۱ رقم) یا نام کاربری (با حروف انگلیسی) وارد کنید.';
  return {
    mode: 'invalid',
    normalized,
    label: 'نام کاربری یا شماره موبایل',
    liveError: invalidError,
    submitError: invalidError,
  };
}

export function validateInstagramUsername(input: string): string | null {
  const value = normalizeUsername(input);
  if (!value) {
    return 'نام کاربری الزامی است.';
  }
  if (!/^[a-z0-9._]+$/.test(value)) {
    return 'نام کاربری فقط می‌تواند شامل حروف انگلیسی، اعداد، نقطه (.) و آندرلاین (_) باشد (بدون حروف فارسی یا فاصله).';
  }
  if (/^\d/.test(value)) {
    return 'نام کاربری نمی‌تواند با عدد شروع شود.';
  }
  if (value.startsWith('.')) {
    return 'نام کاربری نمی‌تواند با نقطه شروع یا تمام شود.';
  }
  if (value.includes('..')) {
    return 'نام کاربری نمی‌تواند شامل دو نقطه پشت سر هم باشد.';
  }
  if (value.length < 3 || value.length > 30) {
    return 'نام کاربری باید بین ۳ تا ۳۰ کاراکتر باشد.';
  }
  if (value.endsWith('.')) {
    return 'نام کاربری نمی‌تواند با نقطه شروع یا تمام شود.';
  }
  if (!/[a-z]/.test(value)) {
    return 'نام کاربری باید حداقل شامل یک حرف انگلیسی باشد.';
  }
  return null;
}
