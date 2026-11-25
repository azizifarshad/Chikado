import type { NotificationItem } from '~~/shared/types';

export default defineEventHandler((_event): NotificationItem[] => {
  const store = useDataStore();
  return store.getNotifications();
});
