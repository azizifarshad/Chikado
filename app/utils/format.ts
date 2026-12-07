import { toEnglishDigits } from '~/utils/username';

/** ۱۴۰۰۰۰۰۰ → ۱۴.۰۰۰.۰۰۰ (مثل طرح) */
export const formatPrice = (n: number) =>
  n.toLocaleString('fa-IR').replace(/[٬,]/g, '.');

export const faNum = (n: number) => n.toLocaleString('fa-IR');

const PERSIAN_ONES = ['', 'یک', 'دو', 'سه', 'چهار', 'پنج', 'شش', 'هفت', 'هشت', 'نه'];
const PERSIAN_TEENS = [
  'ده',
  'یازده',
  'دوازده',
  'سیزده',
  'چهارده',
  'پانزده',
  'شانزده',
  'هفده',
  'هجده',
  'نوزده',
];
const PERSIAN_TENS = ['', '', 'بیست', 'سی', 'چهل', 'پنجاه', 'شصت', 'هفتاد', 'هشتاد', 'نود'];
const PERSIAN_HUNDREDS = [
  '',
  'صد',
  'دویست',
  'سیصد',
  'چهارصد',
  'پانصد',
  'ششصد',
  'هفتصد',
  'هشتصد',
  'نهصد',
];
const PERSIAN_SCALES = ['', 'هزار', 'میلیون', 'میلیارد', 'تریلیون'];

function convertThreeDigitsToPersian(chunk: number): string {
  const parts: string[] = [];
  const hundred = Math.floor(chunk / 100);
  const rem = chunk % 100;

  if (hundred > 0 && PERSIAN_HUNDREDS[hundred]) {
    parts.push(PERSIAN_HUNDREDS[hundred]);
  }
  if (rem >= 10 && rem < 20) {
    parts.push(PERSIAN_TEENS[rem - 10]!);
  } else {
    const ten = Math.floor(rem / 10);
    const one = rem % 10;
    if (ten >= 2 && PERSIAN_TENS[ten]) {
      parts.push(PERSIAN_TENS[ten]);
    }
    if (one > 0 && PERSIAN_ONES[one]) {
      parts.push(PERSIAN_ONES[one]);
    }
  }
  return parts.join(' و ');
}

/** Converts a non-negative integer into full Persian words (e.g., 19000000 -> "نوزده میلیون"). */
export function numberToPersianWords(value: number): string {
  if (!Number.isFinite(value) || value < 0) return '';
  let remaining = Math.floor(value);
  if (remaining === 0) return 'صفر';

  const parts: string[] = [];
  let scaleIndex = 0;

  while (remaining > 0) {
    if (scaleIndex >= PERSIAN_SCALES.length) return '';
    const chunk = remaining % 1000;
    remaining = Math.floor(remaining / 1000);
    if (chunk > 0) {
      const words = convertThreeDigitsToPersian(chunk);
      const scale = PERSIAN_SCALES[scaleIndex];
      parts.unshift(scale ? `${words} ${scale}` : words);
    }
    scaleIndex++;
  }

  return parts.join(' و ');
}

/** Inserts '.' every 3 digits from right to left for an integer digit string ("1000" -> "1.000"). */
export function formatThousandGroupedDigits(raw: string): string {
  const digits = toEnglishDigits(raw).replace(/\D+/g, '').replace(/^0+/, '');
  if (!digits) return '';
  return digits.replace(/\B(?=(\d{3})+(?!\d))/g, '.');
}

/** Parses an input entered in thousand-Toman units into integer Tomans ("1.000" -> 1000000). */
export function parsePriceFromThousandTomanInput(raw: string): number {
  const digits = toEnglishDigits(raw).replace(/\D+/g, '').replace(/^0+/, '');
  if (!digits) return 0;
  const parsed = Number(digits);
  if (!Number.isSafeInteger(parsed) || parsed <= 0) return 0;
  const tomans = parsed * 1000;
  return Number.isSafeInteger(tomans) && tomans > 0 ? tomans : 0;
}

/** Formats stored integer Tomans into the grouped thousand-Toman field value (1500000 -> "1.500"). */
export function formatThousandTomanInput(tomans: number): string {
  if (!Number.isFinite(tomans) || tomans <= 0) return '';
  const thousands = Math.round(tomans / 1000);
  if (thousands <= 0) return '';
  return formatThousandGroupedDigits(String(thousands));
}

/** Formats a positive Toman amount in full Persian words with the "تومان" suffix. */
export function formatPriceInPersianWords(tomans: number): string {
  if (!Number.isSafeInteger(tomans) || tomans <= 0) return '';
  const words = numberToPersianWords(tomans);
  return words ? `${words} تومان` : '';
}

/** Formats E.164 Iranian phone numbers cleanly for UI display ("+989123456789" -> "09123456789"). */
export function formatIranPhoneForDisplay(phoneNumber: string | null | undefined): string {
  if (!phoneNumber) return '';
  const cleaned = toEnglishDigits(phoneNumber).trim();
  if (/^\+989\d{9}$/.test(cleaned)) {
    return `0${cleaned.slice(3)}`;
  }
  if (/^989\d{9}$/.test(cleaned)) {
    return `0${cleaned.slice(2)}`;
  }
  return cleaned;
}
