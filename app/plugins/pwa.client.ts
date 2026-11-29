import type { BeforeInstallPromptEvent } from '~/composables/usePwaInstall';

export default defineNuxtPlugin(() => {
  const { initPwaState, setDeferredPrompt, markInstalled } = usePwaInstall();

  initPwaState();

  window.addEventListener('beforeinstallprompt', (event) => {
    event.preventDefault();
    setDeferredPrompt(event as BeforeInstallPromptEvent);
  });

  window.addEventListener('appinstalled', () => {
    markInstalled();
  });

  if ('serviceWorker' in navigator) {
    window.addEventListener('load', () => {
      navigator.serviceWorker.register('/sw.js').catch(() => {});
    });
  }
});
