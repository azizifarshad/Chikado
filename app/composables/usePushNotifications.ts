type PushPermissionState = 'default' | 'granted' | 'denied' | 'unsupported';

const PUSH_PROMPT_DISMISS_KEY_PREFIX = 'chikado_push_prompt_dismissed_at:';
const PUSH_PROMPT_DISMISS_DURATION_MS = 24 * 60 * 60 * 1000;

function base64UrlToUint8Array(base64String: string): Uint8Array {
  const padding = '='.repeat((4 - (base64String.length % 4)) % 4);
  const base64 = (base64String + padding).replace(/-/g, '+').replace(/_/g, '/');
  const rawData = window.atob(base64);
  const outputArray = new Uint8Array(rawData.length);
  for (let i = 0; i < rawData.length; i++) {
    outputArray[i] = rawData.charCodeAt(i);
  }
  return outputArray;
}

export function usePushNotifications() {
  const auth = useAuth();
  const notify = useNotify();

  const supported = useState<boolean>('push_supported', () => false);
  const permission = useState<PushPermissionState>('push_permission', () => 'default');
  const isSubscribed = useState<boolean>('push_subscribed', () => false);
  const needsIosInstall = useState<boolean>('push_needs_ios_install', () => false);
  const busy = useState<boolean>('push_busy', () => false);
  const initialized = useState<boolean>('push_initialized', () => false);
  const promptDismissed = useState<boolean>('push_prompt_dismissed', () => false);

  function getPromptDismissKey(): string {
    const userId = auth.user.value?.id || 'guest';
    return `${PUSH_PROMPT_DISMISS_KEY_PREFIX}${userId}`;
  }

  function syncPromptDismissState() {
    if (!import.meta.client) return;
    const key = getPromptDismissKey();
    try {
      const raw = window.localStorage.getItem(key);
      if (!raw) {
        promptDismissed.value = false;
        return;
      }
      const ts = Number(raw);
      if (Number.isFinite(ts) && Date.now() - ts < PUSH_PROMPT_DISMISS_DURATION_MS) {
        promptDismissed.value = true;
      } else {
        window.localStorage.removeItem(key);
        promptDismissed.value = false;
      }
    } catch {
      promptDismissed.value = false;
    }
  }

  function dismissPushPrompt() {
    promptDismissed.value = true;
    if (!import.meta.client) return;
    try {
      window.localStorage.setItem(getPromptDismissKey(), String(Date.now()));
    } catch {
      // Ignore storage access failures in private browsing modes.
    }
  }

  async function syncSubscriptionWithServer(sub: globalThis.PushSubscription) {
    if (!auth.isAuthenticated.value) return;
    const json = sub.toJSON();
    if (!json.endpoint || !json.keys?.p256dh || !json.keys?.auth) return;

    await apiFetch('/api/v1/push/subscribe', {
      method: 'POST',
      body: {
        endpoint: json.endpoint,
        keys: {
          p256dh: json.keys.p256dh,
          auth: json.keys.auth,
        },
      },
    });
  }

  async function refreshPushState() {
    if (!import.meta.client) return;

    syncPromptDismissState();

    const ua = window.navigator.userAgent;
    const isIos =
      /iphone|ipad|ipod/i.test(ua) ||
      (window.navigator.platform === 'MacIntel' && window.navigator.maxTouchPoints > 1);
    const isStandalone =
      window.matchMedia('(display-mode: standalone)').matches ||
      (window.navigator as { standalone?: boolean }).standalone === true;

    needsIosInstall.value = isIos && !isStandalone;

    const canUsePush =
      'serviceWorker' in window.navigator &&
      'PushManager' in window &&
      'Notification' in window;

    supported.value = canUsePush;
    if (!canUsePush) {
      permission.value = 'unsupported';
      isSubscribed.value = false;
      initialized.value = true;
      return;
    }

    permission.value = window.Notification.permission as PushPermissionState;

    try {
      const reg = await window.navigator.serviceWorker.getRegistration('/sw.js');
      const existingSub = reg ? await reg.pushManager.getSubscription() : null;
      isSubscribed.value = Boolean(existingSub && permission.value === 'granted');
      if (existingSub && permission.value === 'granted' && auth.isAuthenticated.value) {
        await syncSubscriptionWithServer(existingSub);
      }
    } catch {
      isSubscribed.value = false;
    } finally {
      initialized.value = true;
    }
  }

  async function enablePush(): Promise<boolean> {
    if (!import.meta.client || busy.value) return false;
    await refreshPushState();

    if (needsIosInstall.value) {
      notify.info('در آیفون ابتدا وب‌اپ را با Add to Home Screen نصب کنید و از صفحه اصلی باز کنید.');
      return false;
    }

    if (!supported.value) {
      notify.error('این مرورگر از اعلان پوش پشتیبانی نمی‌کند.');
      return false;
    }

    busy.value = true;
    try {
      const perm = await window.Notification.requestPermission();
      permission.value = perm as PushPermissionState;
      if (perm !== 'granted') {
        notify.info('دسترسی ارسال اعلان تایید نشد.');
        return false;
      }

      const vapid = await apiFetch<{ enabled: boolean; publicKey: string }>(
        '/api/v1/push/vapid-public-key'
      );
      if (!vapid.enabled || !vapid.publicKey) {
        notify.error('کلید سرویس اعلان در سرور تنظیم نشده است.');
        return false;
      }

      const reg =
        (await window.navigator.serviceWorker.getRegistration('/sw.js')) ??
        (await window.navigator.serviceWorker.register('/sw.js'));
      await window.navigator.serviceWorker.ready;

      let sub = await reg.pushManager.getSubscription();
      if (!sub) {
        sub = await reg.pushManager.subscribe({
          userVisibleOnly: true,
          applicationServerKey: base64UrlToUint8Array(vapid.publicKey) as unknown as BufferSource,
        });
      }

      await syncSubscriptionWithServer(sub);
      isSubscribed.value = true;
      notify.success('اعلان‌ها و زنگ یادآور گوشی فعال شد 🔔');
      return true;
    } catch {
      notify.error('فعال‌سازی اعلان گوشی انجام نشد.');
      return false;
    } finally {
      busy.value = false;
    }
  }

  async function disablePush() {
    if (!import.meta.client || busy.value || !supported.value) return;
    busy.value = true;
    try {
      const reg = await window.navigator.serviceWorker.getRegistration('/sw.js');
      const sub = reg ? await reg.pushManager.getSubscription() : null;
      if (sub) {
        await apiFetch('/api/v1/push/unsubscribe', {
          method: 'POST',
          body: { endpoint: sub.endpoint },
        }).catch(() => {});
        await sub.unsubscribe();
      }
      isSubscribed.value = false;
      notify.info('اعلان گوشی غیرفعال شد.');
    } finally {
      busy.value = false;
    }
  }

  return {
    supported,
    permission,
    isSubscribed,
    needsIosInstall,
    busy,
    initialized,
    promptDismissed,
    refreshPushState,
    dismissPushPrompt,
    enablePush,
    disablePush,
  };
}
