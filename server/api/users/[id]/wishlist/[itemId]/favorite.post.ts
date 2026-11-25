export default defineEventHandler((event) => {
  const id = getRouterParam(event, 'id');
  const itemIdParam = getRouterParam(event, 'itemId');

  if (!id || !itemIdParam) {
    throw createError({ statusCode: 400, statusMessage: 'پارامترهای درخواست ناقص است' });
  }

  const itemId = Number(itemIdParam);
  if (Number.isNaN(itemId)) {
    throw createError({ statusCode: 400, statusMessage: 'شناسه آیتم معتبر نیست' });
  }

  const store = useDataStore();
  return store.toggleFavoriteWishlistItem(id, itemId);
});
