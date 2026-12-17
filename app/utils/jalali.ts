import { jalaaliMonthLength, toGregorian, toJalaali } from 'jalaali-js';
import type { CalendarEvent, JDate } from '~~/shared/types';

export type { CalendarEvent, JDate };

/* -------------------------------------------------------------------------- */
/* Constants                                                                  */
/* -------------------------------------------------------------------------- */

export const JALALI_MONTHS = [
  'فروردین',
  'اردیبهشت',
  'خرداد',
  'تیر',
  'مرداد',
  'شهریور',
  'مهر',
  'آبان',
  'آذر',
  'دی',
  'بهمن',
  'اسفند',
] as const;

/** Indexed by JS `Date.getDay()` (0 = Sunday). */
export const WEEKDAYS_SHORT = ['ی', 'د', 'س', 'چ', 'پ', 'ج', 'ش'] as const;

/* -------------------------------------------------------------------------- */
/* Digits                                                                     */
/* -------------------------------------------------------------------------- */

export function toFa(value: number | string): string {
  return String(value).replace(/\d/g, (d) => '۰۱۲۳۴۵۶۷۸۹'[Number(d)] as string);
}

/* -------------------------------------------------------------------------- */
/* Conversion                                                                 */
/* -------------------------------------------------------------------------- */

export function dateToJ(date: Date): JDate {
  const { jy, jm, jd } = toJalaali(date);
  return { jy, jm, jd };
}

/** Returns a local-midnight Date for the given Jalali date. */
export function jToDate({ jy, jm, jd }: JDate): Date {
  const { gy, gm, gd } = toGregorian(jy, jm, jd);
  return new Date(gy, gm - 1, gd);
}

/** Parses a Gregorian ISO date string (`YYYY-MM-DD`) into a Jalali date without timezone shifts. */
export function isoToJ(iso: string | null | undefined): JDate | null {
  if (!iso) return null;
  const match = /^(\d{4})-(\d{2})-(\d{2})/.exec(iso.trim());
  if (!match) return null;
  const gy = Number(match[1]);
  const gm = Number(match[2]);
  const gd = Number(match[3]);
  if (!gy || gm < 1 || gm > 12 || gd < 1 || gd > 31) return null;
  const { jy, jm, jd } = toJalaali(gy, gm, gd);
  return { jy, jm, jd };
}

/** Formats a Jalali date as a Gregorian ISO date string (`YYYY-MM-DD`). */
export function jToIso(j: JDate): string {
  const { gy, gm, gd } = toGregorian(j.jy, j.jm, j.jd);
  return `${String(gy).padStart(4, '0')}-${String(gm).padStart(2, '0')}-${String(gd).padStart(2, '0')}`;
}

export function monthLength(jy: number, jm: number): number {
  return jalaaliMonthLength(jy, jm);
}

export function sameDay(a: JDate, b: JDate): boolean {
  return a.jy === b.jy && a.jm === b.jm && a.jd === b.jd;
}

export function formatJ(j: Pick<JDate, 'jm' | 'jd'>): string {
  return `${toFa(j.jd)} ${JALALI_MONTHS[j.jm - 1]}`;
}

export function formatJFull(j: JDate): string {
  return `${formatJ(j)} ${toFa(j.jy)}`;
}

export function compareJDate(a: JDate, b: JDate): number {
  if (a.jy !== b.jy) return a.jy - b.jy;
  if (a.jm !== b.jm) return a.jm - b.jm;
  return a.jd - b.jd;
}

/** Current Gregorian calendar date (YYYY-MM-DD) in Asia/Tehran. */
export function tehranTodayIso(): string {
  try {
    const parts = new Intl.DateTimeFormat('en-US', {
      timeZone: 'Asia/Tehran',
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
    }).formatToParts(new Date());
    const y = parts.find((p) => p.type === 'year')?.value;
    const m = parts.find((p) => p.type === 'month')?.value;
    const d = parts.find((p) => p.type === 'day')?.value;
    if (y && m && d) return `${y}-${m}-${d}`;
  } catch {
    // Fallback to local date below
  }
  const now = new Date();
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
}

export function tehranTodayJ(): JDate {
  return isoToJ(tehranTodayIso()) ?? dateToJ(new Date());
}

/** Mirrors .NET DateOnly.AddYears for Gregorian ISO dates (clamps Feb 29 to Feb 28). */
export function addYearsIso(iso: string, years: number): string {
  const match = /^(\d{4})-(\d{2})-(\d{2})/.exec(iso.trim());
  if (!match) return iso;
  const targetYear = Number(match[1]) + years;
  const gm = Number(match[2]);
  const gd = Number(match[3]);
  const daysInTargetMonth = new Date(Date.UTC(targetYear, gm, 0)).getUTCDate();
  const clampedDay = Math.min(gd, daysInTargetMonth);
  return `${String(targetYear).padStart(4, '0')}-${String(gm).padStart(2, '0')}-${String(clampedDay).padStart(2, '0')}`;
}

export function formatIsoToJFull(iso: string | null | undefined): string {
  const j = isoToJ(iso);
  return j ? formatJFull(j) : '';
}

/** How many empty cells precede day 1 in a Saturday-first grid (Saturday = 0 … Friday = 6). */
export function firstWeekdayOffset(jy: number, jm: number): number {
  return (jToDate({ jy, jm, jd: 1 }).getDay() + 1) % 7;
}

/* -------------------------------------------------------------------------- */
/* FullCalendar range                                                         */
/* -------------------------------------------------------------------------- */

/**
 * Week-aligned (Saturday → Friday) range that fully contains the Jalali month
 * of `date`. The end is exclusive, as FullCalendar expects.
 */
export function jalaliMonthRange(date: Date): { start: Date; end: Date } {
  const { jy, jm } = dateToJ(date);
  const first = jToDate({ jy, jm, jd: 1 });
  const last = jToDate({ jy, jm, jd: monthLength(jy, jm) });

  const offsetOf = (d: Date) => (d.getDay() + 1) % 7;

  const start = new Date(first.getFullYear(), first.getMonth(), first.getDate() - offsetOf(first));
  const end = new Date(
    last.getFullYear(),
    last.getMonth(),
    last.getDate() + 1 + (6 - offsetOf(last)),
  );

  return { start, end };
}

/* -------------------------------------------------------------------------- */
/* Events                                                                     */
/* -------------------------------------------------------------------------- */

export function eventsOn(day: JDate, events: CalendarEvent[]): CalendarEvent[] {
  return events.filter(
    (e) =>
      e.jm === day.jm &&
      e.jd === day.jd &&
      (e.repeat === 'yearly' ? !e.excludedYears?.includes(day.jy) : e.jy === day.jy),
  );
}

/** Next occurrence of an event on or after `from` (or null if it has passed). */
export function nextOccurrence(event: CalendarEvent, from: JDate): JDate | null {
  const fromTime = jToDate(from).getTime();
  const years =
    event.repeat === 'yearly'
      ? [0, 1, 2, 3, 4].map((n) => from.jy + n)
      : event.jy != null
        ? [event.jy]
        : [];

  for (const jy of years) {
    if (event.jd > monthLength(jy, event.jm)) continue;
    if (event.excludedYears?.includes(jy)) continue;
    const candidate = { jy, jm: event.jm, jd: event.jd };
    if (jToDate(candidate).getTime() >= fromTime) return candidate;
  }
  return null;
}
