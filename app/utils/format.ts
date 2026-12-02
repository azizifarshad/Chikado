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

/** Parses an input entered in thousand-Toman units into integer Tomans (19000 -> 19000000). */
export function parsePriceFromThousandTomanInput(raw: string): number {
  const cleaned = toEnglishDigits(raw).trim().replace(/[٬,\s]/g, '');
  if (!cleaned) return 0;
  const parsed = Number(cleaned);
  if (!Number.isFinite(parsed) || parsed <= 0) return 0;
  const tomans = Math.round(parsed * 1000);
  return Number.isSafeInteger(tomans) && tomans > 0 ? tomans : 0;
}

/** Formats stored integer Tomans into the thousand-Toman form field value (19000000 -> "19000"). */
export function formatThousandTomanInput(tomans: number): string {
  if (!Number.isFinite(tomans) || tomans <= 0) return '';
  const thousands = tomans / 1000;
  return Number.isInteger(thousands)
    ? String(thousands)
    : String(Number(thousands.toFixed(3)));
}

/** Formats a positive Toman amount in full Persian words with the "تومان" suffix. */
export function formatPriceInPersianWords(tomans: number): string {
  if (!Number.isSafeInteger(tomans) || tomans <= 0) return '';
  const words = numberToPersianWords(tomans);
  return words ? `${words} تومان` : '';
}
