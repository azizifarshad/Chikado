export default defineEventHandler((_event): { success: boolean } => {
  const store = useDataStore();
  store.markAllNotificationsAsRead();
  return { success: true };
});
