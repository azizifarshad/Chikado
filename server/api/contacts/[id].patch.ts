import type { Contact, UpdateContactInput } from '~~/shared/types';

export default defineEventHandler(async (event): Promise<Contact> => {
  const id = getRouterParam(event, 'id');
  if (!id) {
    throw createError({ statusCode: 400, statusMessage: 'شناسه مخاطب الزامی است' });
  }

  const body = await readBody<UpdateContactInput>(event);
  if (!body || typeof body.name !== 'string') {
    throw createError({ statusCode: 400, statusMessage: 'نام جدید مخاطب الزامی است' });
  }

  const store = useDataStore();
  return store.updateContact(id, body.name);
});
