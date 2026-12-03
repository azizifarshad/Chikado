import type { MatchPhoneEntryInput } from '~~/shared/types';
import { toEnglishDigits } from './username';

const INVITE_SMS_BODY =
  'بیا توی چیکادو لیستت رو بساز تا ما بدونیم برات چی کادو بخریم.\nhttps://chikado.fun';

interface ContactPickerEntry {
  name?: string[];
  tel?: string[];
}

interface NavigatorWithContacts extends Navigator {
  contacts?: {
    select: (
      properties: Array<'name' | 'tel'>,
      options?: { multiple?: boolean }
    ) => Promise<ContactPickerEntry[]>;
  };
}

export function supportsContactPicker(): boolean {
  if (!import.meta.client) return false;
  const nav = window.navigator as NavigatorWithContacts;
  return Boolean(nav.contacts && typeof nav.contacts.select === 'function');
}

export function sanitizeDialablePhone(raw: string): string {
  const english = toEnglishDigits(raw).trim();
  const hasPlus = english.startsWith('+');
  const digits = english.replace(/\D+/g, '');
  if (!digits) return '';
  return hasPlus ? `+${digits}` : digits;
}

export function buildInviteSmsUrl(phoneNumber: string): string {
  const dialable = sanitizeDialablePhone(phoneNumber);
  const encodedBody = encodeURIComponent(INVITE_SMS_BODY);
  const ua = import.meta.client ? window.navigator.userAgent : '';
  const isIos =
    /iphone|ipad|ipod/i.test(ua) ||
    (import.meta.client &&
      window.navigator.platform === 'MacIntel' &&
      window.navigator.maxTouchPoints > 1);
  return isIos ? `sms:${dialable}&body=${encodedBody}` : `sms:${dialable}?body=${encodedBody}`;
}

export async function pickDeviceContacts(): Promise<MatchPhoneEntryInput[] | null> {
  if (!supportsContactPicker()) return null;
  const nav = window.navigator as NavigatorWithContacts;
  const picked = await nav.contacts!.select(['name', 'tel'], { multiple: true });
  const entries: MatchPhoneEntryInput[] = [];
  const seen = new Set<string>();

  for (const item of picked) {
    const rawName = (item.name?.[0] ?? '').trim();
    for (const rawTel of item.tel ?? []) {
      const cleanedTel = rawTel.trim();
      const key = sanitizeDialablePhone(cleanedTel);
      if (!cleanedTel || !key || seen.has(key)) continue;
      seen.add(key);
      entries.push({
        name: rawName || cleanedTel,
        phoneNumber: cleanedTel,
      });
    }
  }

  return entries;
}

function decodeQuotedPrintableUtf8(value: string): string {
  const bytes: number[] = [];
  for (let i = 0; i < value.length; i++) {
    if (value[i] === '=' && i + 2 < value.length && /^[0-9A-Fa-f]{2}$/.test(value.slice(i + 1, i + 3))) {
      bytes.push(Number.parseInt(value.slice(i + 1, i + 3), 16));
      i += 2;
    } else {
      const encoded = new TextEncoder().encode(value[i]);
      bytes.push(...encoded);
    }
  }
  try {
    return new TextDecoder('utf-8').decode(new Uint8Array(bytes));
  } catch {
    return value;
  }
}

export function parseVcfContacts(vcfText: string): MatchPhoneEntryInput[] {
  // Unfold soft line breaks (RFC 2425 / Quoted-Printable =)
  const unfolded = vcfText
    .replace(/=\r?\n/g, '')
    .replace(/\r?\n[ \t]/g, '');
  const cards = unfolded.split(/BEGIN:VCARD/i);
  const entries: MatchPhoneEntryInput[] = [];
  const seen = new Set<string>();

  for (const card of cards) {
    if (!/END:VCARD/i.test(card)) continue;
    let fn = '';
    const phones: string[] = [];

    for (const rawLine of card.split(/\r?\n/)) {
      const colonIdx = rawLine.indexOf(':');
      if (colonIdx === -1) continue;
      const meta = rawLine.slice(0, colonIdx).toUpperCase();
      let val = rawLine.slice(colonIdx + 1).trim();
      if (!val) continue;

      if (meta.includes('ENCODING=QUOTED-PRINTABLE')) {
        val = decodeQuotedPrintableUtf8(val);
      }

      if (meta === 'FN' || meta.startsWith('FN;')) {
        fn = val;
      } else if (!fn && (meta === 'N' || meta.startsWith('N;'))) {
        fn = val
          .split(';')
          .map((p) => p.trim())
          .filter(Boolean)
          .reverse()
          .join(' ');
      } else if (meta === 'TEL' || meta.startsWith('TEL;')) {
        phones.push(val.replace(/^tel:/i, '').trim());
      }
    }

    for (const phone of phones) {
      const key = sanitizeDialablePhone(phone);
      if (!phone || !key || seen.has(key)) continue;
      seen.add(key);
      entries.push({
        name: fn || phone,
        phoneNumber: phone,
      });
    }
  }

  return entries;
}
