export interface BeforeInstallPromptEvent extends Event {
  prompt: () => Promise<void>;
  userChoice: Promise<{ outcome: 'accepted' | 'dismissed'; platform: string }>;
}

const DISMISS_STORAGE_KEY = 'chikado_pwa_banner_dismissed_at';
const DISMISS_DURATION_MS = 7 * 24 * 60 * 60 * 1000;

/**
 * Manages mobile PWA installation state across Android Chromium and iOS Safari.
 */
export function usePwaInstall() {
  const deferredPrompt = useState<BeforeInstallPromptEvent | null>(
    'pwa-deferred-prompt',
    () => null
  );
  const isInstalled = useState<boolean>('pwa-installed', () => false);
  const isIos = useState<boolean>('pwa-is-ios', () => false);
  const isMobile = useState<boolean>('pwa-is-mobile', () => false);
  const dismissed = useState<boolean>('pwa-banner-dismissed', () => false);

  const initPwaState = () => {
    if (!import.meta.client) return;

    const standalone =
      window.matchMedia('(display-mode: standalone)').matches ||
      (window.navigator as { standalone?: boolean }).standalone === true;
    isInstalled.value = standalone;

    const ua = window.navigator.userAgent;
    const ios =
      /iphone|ipad|ipod/i.test(ua) ||
      (window.navigator.platform === 'MacIntel' && window.navigator.maxTouchPoints > 1);
    isIos.value = ios;
    isMobile.value =
      ios || /android|mobile/i.test(ua) || window.matchMedia('(pointer: coarse)').matches;

    try {
      const raw = window.localStorage.getItem(DISMISS_STORAGE_KEY);
      if (raw) {
        const ts = Number(raw);
        if (Number.isFinite(ts) && Date.now() - ts < DISMISS_DURATION_MS) {
          dismissed.value = true;
        } else {
          window.localStorage.removeItem(DISMISS_STORAGE_KEY);
        }
      }
    } catch {
      // Ignore storage access failures in private browsing modes.
    }
  };

  const setDeferredPrompt = (event: BeforeInstallPromptEvent | null) => {
    deferredPrompt.value = event;
  };

  const markInstalled = () => {
    isInstalled.value = true;
    deferredPrompt.value = null;
  };

  const promptInstall = async () => {
    if (!deferredPrompt.value) return false;
    await deferredPrompt.value.prompt();
    const { outcome } = await deferredPrompt.value.userChoice;
    deferredPrompt.value = null;
    if (outcome === 'accepted') {
      isInstalled.value = true;
      return true;
    }
    return false;
  };

  const dismiss = () => {
    dismissed.value = true;
    if (!import.meta.client) return;
    try {
      window.localStorage.setItem(DISMISS_STORAGE_KEY, String(Date.now()));
    } catch {
      // Ignore storage access failures.
    }
  };

  const canPromptNative = computed(() => deferredPrompt.value !== null);
  const showIosGuide = computed(() => isIos.value && isMobile.value && !canPromptNative.value);
  const canShowBanner = computed(
    () => !isInstalled.value && !dismissed.value && (canPromptNative.value || showIosGuide.value)
  );

  return {
    isInstalled,
    isIos,
    canPromptNative,
    showIosGuide,
    canShowBanner,
    initPwaState,
    setDeferredPrompt,
    markInstalled,
    promptInstall,
    dismiss,
  };
}
