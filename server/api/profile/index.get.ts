import type { ProfileResponse } from '~~/shared/types';

export default defineEventHandler((_event): ProfileResponse => {
  const store = useDataStore();
  return store.getProfile();
});
