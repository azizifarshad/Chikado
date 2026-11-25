import type { WishlistData } from '~~/shared/types';

export default defineEventHandler((event): WishlistData => {
  const id = getRouterParam(event, 'id');
  if (!id) {
    throw createError({ statusCode: 400, statusMessage: 'شناسه کاربر الزامی است' });
  }

  const store = useDataStore();
  const list = store.getWishlistByUserId(id);
  if (!list) {
    throw createError({ statusCode: 404, statusMessage: 'ویش‌لیست پیدا نشد' });
  }

  return list;
});
