export default defineEventHandler((event): { success: boolean } => {
  const id = getRouterParam(event, 'id');
  if (!id) {
    throw createError({ statusCode: 400, statusMessage: 'شناسه اعلان الزامی است' });
  }

  const store = useDataStore();
  const success = store.markNotificationAsRead(id);
  if (!success) {
    throw createError({ statusCode: 404, statusMessage: 'اعلان پیدا نشد' });
  }

  return { success: true };
});
