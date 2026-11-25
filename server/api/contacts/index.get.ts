import type { Contact } from '~~/shared/types';

export default defineEventHandler((_event): Contact[] => {
  const store = useDataStore();
  return store.getContacts();
});
