import type { Contact, CreateContactInput } from '~~/shared/types';

export default defineEventHandler(async (event): Promise<Contact> => {
  const body = await readBody<CreateContactInput>(event);
  if (!body || !body.userId) {
    throw createError({ statusCode: 400, statusMessage: 'شناسه کاربر برای افزودن به مخاطبین الزامی است' });
  }

  const store = useDataStore();
  return store.addContact(body.userId);
});
