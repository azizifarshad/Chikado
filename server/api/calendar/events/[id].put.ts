import type { CalendarEvent, UpdateCalendarEventInput } from '~~/shared/types';

export default defineEventHandler(async (event): Promise<CalendarEvent> => {
  const id = getRouterParam(event, 'id');
  if (!id) {
    throw createError({ statusCode: 400, statusMessage: 'شناسه مناسبت الزامی است' });
  }

  const body = await readBody<UpdateCalendarEventInput>(event);
  if (!body) {
    throw createError({ statusCode: 400, statusMessage: 'داده‌ای برای ویرایش ارسال نشده است' });
  }

  const store = useDataStore();
  return store.updateCalendarEvent(id, body);
});
