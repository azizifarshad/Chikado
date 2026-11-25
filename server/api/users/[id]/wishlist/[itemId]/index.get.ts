import type { WishlistItemDetailResponse } from '~~/shared/types';

export default defineEventHandler((event): WishlistItemDetailResponse => {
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
  const res = store.getWishlistItem(id, itemId);
  if (!res) {
    throw createError({ statusCode: 404, statusMessage: 'کادو پیدا نشد' });
  }

  return res;
});
