import type { ReservedItem } from '~~/shared/types';

export default defineEventHandler((_event): ReservedItem[] => {
  const store = useDataStore();
  return store.getReservedByMe();
});
