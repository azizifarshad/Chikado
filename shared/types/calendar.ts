export interface JDate {
  jy: number;
  jm: number;
  jd: number;
}

export type CalendarEventRepeat = 'yearly' | 'none';
export type CalendarEventSource = 'admin' | 'system' | 'user';
export type CalendarEventCategory = 'occasion' | 'birthday' | 'personal';

export interface CalendarEvent {
  id: string;
  title: string;
  subtitle?: string;
  icon: string;
  jm: number;
  jd: number;
  jy?: number;
  repeat: CalendarEventRepeat;
  excludedYears?: number[];
  source: CalendarEventSource;
  category?: CalendarEventCategory;
}

export interface CreateCalendarEventInput {
  title: string;
  subtitle?: string;
  icon: string;
  jy?: number;
  jm: number;
  jd: number;
  repeat: CalendarEventRepeat;
}

export interface UpdateCalendarEventInput {
  title?: string;
  subtitle?: string;
  icon?: string;
  jy?: number;
  jm?: number;
  jd?: number;
  repeat?: CalendarEventRepeat;
  excludedYears?: number[];
}
