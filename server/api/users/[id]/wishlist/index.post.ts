import type { CreateWishlistItemInput, WishlistEntry } from '~~/shared/types';

export default defineEventHandler(async (event): Promise<WishlistEntry> => {
  const id = getRouterParam(event, 'id');
  if (!id) {
    throw createError({ statusCode: 400, statusMessage: 'شناسه کاربر الزامی است' });
  }

  const body = await readBody<CreateWishlistItemInput>(event);
  if (!body || !body.title) {
    throw createError({ statusCode: 400, statusMessage: 'عنوان کادو الزامی است' });
  }

  const store = useDataStore();
  return store.addWishlistItem(id, body);
});
