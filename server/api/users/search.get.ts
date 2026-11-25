import type { ProfileUser } from '~~/shared/types';

export default defineEventHandler((event): ProfileUser[] => {
  const query = getQuery(event);
  const q = typeof query.q === 'string' ? query.q : '';
  const store = useDataStore();
  return store.searchUsers(q);
});
