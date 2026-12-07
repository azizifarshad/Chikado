export default defineNuxtPlugin(() => {
  if (useRuntimeConfig().public.appTarget === 'admin') {
    return;
  }

  const auth = useAuth();
  const realtime = useRealtime();
  const notifications = useNotifications();
  const contacts = useContacts();
  const push = usePushNotifications();

  watch(
    () => auth.isAuthenticated.value,
    (loggedIn) => {
      if (loggedIn) {
        realtime.connect();
        void notifications.fetchNotifications(true);
        void push.refreshPushState();
      } else {
        realtime.disconnect();
      }
    },
    { immediate: true }
  );

  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'visible' && auth.isAuthenticated.value) {
      realtime.connect();
      void notifications.fetchNotifications(true);
      if (contacts.isLoaded.value) {
        void contacts.fetchContacts();
      }
    }
  });

  window.addEventListener('online', () => {
    if (auth.isAuthenticated.value) {
      realtime.connect();
      void notifications.fetchNotifications(true);
    }
  });
});
