import type { AboutPageData } from '~~/shared/types';

export default defineEventHandler((_event): AboutPageData => {
  const store = useDataStore();
  return store.getAboutData();
});
