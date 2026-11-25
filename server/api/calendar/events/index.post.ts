import type { CalendarEvent, CreateCalendarEventInput } from '~~/shared/types';

export default defineEventHandler(async (event): Promise<CalendarEvent> => {
  const body = await readBody<CreateCalendarEventInput>(event);
  if (!body || !body.title || !body.jm || !body.jd) {
    throw createError({ statusCode: 400, statusMessage: 'اطلاعات مناسبت ناقص است' });
  }

  const store = useDataStore();
  return store.addCalendarEvent(body);
});
