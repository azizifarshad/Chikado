import type { CalendarEvent } from '~~/shared/types';

export const INITIAL_CALENDAR_EVENTS: CalendarEvent[] = [
  {
    id: 'a1',
    title: 'نوروز',
    icon: '🌱',
    jm: 1,
    jd: 1,
    repeat: 'yearly',
    source: 'admin',
  },
  {
    id: 'a2',
    title: 'شب یلدا',
    icon: '🍉',
    jm: 9,
    jd: 30,
    repeat: 'yearly',
    source: 'admin',
  },
  {
    id: 'u1',
    title: 'تولد نیکا',
    subtitle: 'یک مناسبت مهم',
    icon: '🎂',
    jy: 1405,
    jm: 6,
    jd: 3,
    repeat: 'yearly',
    source: 'user',
  },
  {
    id: 'u2',
    title: 'تولد علی',
    subtitle: 'یک مناسبت مهم',
    icon: '🎂',
    jy: 1405,
    jm: 6,
    jd: 18,
    repeat: 'yearly',
    source: 'user',
  },
];
