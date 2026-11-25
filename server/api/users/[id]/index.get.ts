import type { ProfileUser } from '~~/shared/types';

export default defineEventHandler((event): ProfileUser => {
  const id = getRouterParam(event, 'id');
  if (!id) {
    throw createError({ statusCode: 400, statusMessage: 'شناسه کاربر الزامی است' });
  }

  const store = useDataStore();
  const user = store.getUserById(id);
  if (!user) {
    throw createError({ statusCode: 404, statusMessage: 'کاربر مورد نظر یافت نشد' });
  }

  return user;
});
