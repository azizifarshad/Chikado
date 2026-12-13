export function toEnglishDigits(input: string): string {
  return input
    .replace(/[۰-۹]/g, (d) => String(d.charCodeAt(0) - 0x06f0))
    .replace(/[٠-٩]/g, (d) => String(d.charCodeAt(0) - 0x0660));
}

/**
 * Sanitizes an Iranian mobile phone input while typing or pasting:
 * - Converts Persian/Arabic digits to English digits
 * - Leaves numbers starting with `0` untouched (aside from stripping non-digits and `0098` normalization)
 * - Auto-prepends `0` when starting with `9` (e.g. `912...` -> `0912...`)
 * - Normalizes pasted international forms (`+989...`, `00989...`, `989...`) to local 11-digit `09xxxxxxxxx`
 * - Keeps other non-0/non-9 leading digits untouched so existing validation reports invalid prefixes
 */
export function sanitizeIranPhoneInput(input: string): string {
  const english = toEnglishDigits(input);
  const trimmed = english.trim();
  let digits = english.replace(/\D+/g, '');
  if (!digits) return '';

  if (digits.startsWith('009809')) {
    digits = digits.slice(4);
  } else if (digits.startsWith('00989')) {
    digits = `0${digits.slice(4)}`;
  } else if (trimmed.startsWith('+98') && digits.startsWith('9809')) {
    digits = digits.slice(2);
  } else if (trimmed.startsWith('+98') && digits.startsWith('989')) {
    digits = `0${digits.slice(2)}`;
  } else if (digits.startsWith('9809') && digits.length >= 13) {
    digits = digits.slice(2);
  } else if (digits.startsWith('989') && digits.length >= 12) {
    digits = `0${digits.slice(2)}`;
  } else if (digits.startsWith('9')) {
    digits = `0${digits}`;
  }

  return digits.slice(0, 11);
}

function isLoginPhoneCandidate(englishInput: string): boolean {
  return /^\s*(?:\d|\+98[\s()-]*0?9)/.test(englishInput);
}

function setCaretAfterSuffix(
  el: HTMLInputElement,
  sanitized: string,
  suffixRaw: string
): void {
  if (typeof el.setSelectionRange !== 'function') return;

  const englishSuffix = toEnglishDigits(suffixRaw);
  let nextCaret: number;

  if (englishSuffix && sanitized.endsWith(englishSuffix)) {
    nextCaret = sanitized.length - englishSuffix.length;
  } else {
    const digitsAfterCaret = englishSuffix.replace(/\D+/g, '').length;
    if (digitsAfterCaret === 0) {
      nextCaret = sanitized.length;
    } else {
      nextCaret = sanitized.length;
      let seenDigits = 0;
      for (let i = sanitized.length - 1; i >= 0 && seenDigits < digitsAfterCaret; i--) {
        if (/\d/.test(sanitized[i]!)) {
          seenDigits++;
        }
        nextCaret = i;
      }
    }
  }

  try {
    el.setSelectionRange(nextCaret, nextCaret);
  } catch {
    // Ignore selection errors on unsupported input types.
  }
}

export function applySanitizedInput(
  el: HTMLInputElement,
  sanitizer: (raw: string) => string
): string {
  const raw = el.value;
  const caret = el.selectionStart ?? raw.length;
  const suffixRaw = raw.slice(caret);
  const sanitized = sanitizer(raw);

  if (el.value !== sanitized) {
    el.value = sanitized;
    setCaretAfterSuffix(el, sanitized, suffixRaw);
  }

  return sanitized;
}

export function applySanitizedPaste(
  event: ClipboardEvent,
  sanitizer: (raw: string) => string
): string | null {
  const pasted = event.clipboardData?.getData('text');
  if (pasted === undefined) return null;

  const el = event.target as HTMLInputElement | null;
  if (!el) return null;

  event.preventDefault();
  const start = el.selectionStart ?? el.value.length;
  const end = el.selectionEnd ?? start;
  const suffixRaw = el.value.slice(end);
  const nextRaw = `${el.value.slice(0, start)}${pasted}${suffixRaw}`;
  const sanitized = sanitizer(nextRaw);

  if (el.value !== sanitized) {
    el.value = sanitized;
  }
  setCaretAfterSuffix(el, sanitized, suffixRaw);

  return sanitized;
}

export function createSanitizedInputHandlers(
  target: { value: string },
  sanitizer: (raw: string) => string,
  onAfterUpdate?: () => void
) {
  return {
    onInput(event: Event) {
      onAfterUpdate?.();
      target.value = applySanitizedInput(event.target as HTMLInputElement, sanitizer);
    },
    onPaste(event: ClipboardEvent) {
      const next = applySanitizedPaste(event, sanitizer);
      if (next !== null) {
        onAfterUpdate?.();
        target.value = next;
      }
    },
  };
}

export function sanitizeLoginIdentifierInput(input: string): string {
  const normalized = toEnglishDigits(input);
  if (isLoginPhoneCandidate(normalized)) {
    return sanitizeIranPhoneInput(normalized);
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

  if (isLoginPhoneCandidate(normalized)) {
    const compact = normalized.replace(/[\s()-]+/g, '');
    const autoNormalized = /^(?:\+980?9\d{9}|00980?9\d{9}|980?9\d{9}|9\d{9})$/.test(compact)
      ? sanitizeIranPhoneInput(compact)
      : normalized;

    const hasNonDigits = !/^\d+$/.test(autoNormalized);
    const tooLong = autoNormalized.length > 11;
    let liveError: string | null = null;
    if (hasNonDigits) {
      liveError = 'شماره موبایل فقط باید شامل اعداد باشد.';
    } else if (tooLong) {
      liveError = 'شماره موبایل نمی‌تواند بیشتر از ۱۱ رقم باشد.';
    }

    const submitError =
      liveError ??
      (!/^09\d{9}$/.test(autoNormalized)
        ? 'شماره موبایل معتبر ۱۱ رقمی (شروع با 09) وارد کنید.'
        : null);

    return {
      mode: 'phone',
      normalized: autoNormalized,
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
