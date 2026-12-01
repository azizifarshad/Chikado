const PROACTIVE_REFRESH_THRESHOLD_MS = 45 * 60 * 1000;
const CHECK_INTERVAL_MS = 10 * 60 * 1000;

export default defineNuxtPlugin(() => {
  const auth = useAuth();

  async function refreshIfNeeded() {
    if (!auth.isAuthenticated.value && !auth.hasSessionHint()) {
      return;
    }

    const lastAuthAt = auth.getLastAuthTimestamp();
    if (lastAuthAt > 0 && Date.now() - lastAuthAt < PROACTIVE_REFRESH_THRESHOLD_MS) {
      return;
    }

    await auth.refreshSession();
  }

  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'visible') {
      void refreshIfNeeded();
    }
  });

  window.addEventListener('pageshow', () => {
    void refreshIfNeeded();
  });

  window.addEventListener('focus', () => {
    void refreshIfNeeded();
  });

  window.setInterval(() => {
    if (document.visibilityState === 'visible') {
      void refreshIfNeeded();
    }
  }, CHECK_INTERVAL_MS);
});
