import type { CalendarEvent } from '~~/shared/types';

export default defineEventHandler((_event): CalendarEvent[] => {
  const store = useDataStore();
  return store.getCalendarEvents();
});
