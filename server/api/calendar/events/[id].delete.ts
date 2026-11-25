export default defineEventHandler((event): { success: boolean } => {
  const id = getRouterParam(event, 'id');
  if (!id) {
    throw createError({ statusCode: 400, statusMessage: 'شناسه مناسبت الزامی است' });
  }

  const query = getQuery(event);
  const yearParam = query.year ? Number(query.year) : undefined;

  const store = useDataStore();
  const deleted = store.deleteCalendarEvent(id, yearParam);
  if (!deleted) {
    throw createError({ statusCode: 404, statusMessage: 'مناسبت پیدا نشد' });
  }

  return { success: true };
});
