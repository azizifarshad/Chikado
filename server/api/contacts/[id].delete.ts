export default defineEventHandler((event): { success: boolean } => {
  const id = getRouterParam(event, 'id');
  if (!id) {
    throw createError({ statusCode: 400, statusMessage: 'شناسه مخاطب الزامی است' });
  }

  const store = useDataStore();
  const deleted = store.deleteContact(id);
  if (!deleted) {
    throw createError({ statusCode: 404, statusMessage: 'مخاطب پیدا نشد' });
  }

  return { success: true };
});
