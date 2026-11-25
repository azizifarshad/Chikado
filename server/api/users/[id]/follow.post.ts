export default defineEventHandler((event) => {
  const id = getRouterParam(event, 'id');
  if (!id) {
    throw createError({ statusCode: 400, statusMessage: 'شناسه کاربر الزامی است' });
  }

  const store = useDataStore();
  return store.toggleFollowUser(id);
});
