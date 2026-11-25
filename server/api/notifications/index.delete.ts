export default defineEventHandler((_event): { success: boolean } => {
  const store = useDataStore();
  store.clearAllNotifications();
  return { success: true };
});
