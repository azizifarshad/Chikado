import type { UserGender } from '~~/shared/types';

export interface AuthUser {
  id: string;
  username: string;
  phoneNumber: string;
  name: string;
  avatar: string;
  birthDate: string;
  gender: UserGender;
  role: string;
  isPhoneVerified: boolean;
}

export interface AuthApiResponse {
  success: boolean;
  message: string;
  user?: AuthUser;
}

const SESSION_HINT_KEY = 'chikado_has_session';
const LAST_AUTH_AT_KEY = 'chikado_last_auth_at';
let activeClientRefresh: Promise<AuthUser | null> | null = null;

function getErrorStatus(err: unknown): number | undefined {
  if (!err || typeof err !== 'object') return undefined;
  const e = err as {
    statusCode?: number;
    status?: number;
    response?: { status?: number };
    data?: { statusCode?: number };
  };
  return e.statusCode ?? e.status ?? e.response?.status ?? e.data?.statusCode;
}

function splitSetCookieHeader(headerValue: string): string[] {
  const results: string[] = [];
  let start = 0;
  let inExpires = false;

  for (let i = 0; i < headerValue.length; i++) {
    const ch = headerValue[i];
    if (!inExpires && headerValue.slice(i, i + 8).toLowerCase() === 'expires=') {
      inExpires = true;
      continue;
    }
    if (inExpires && ch === ';') {
      inExpires = false;
      continue;
    }
    if (!inExpires && ch === ',') {
      const candidate = headerValue.slice(start, i).trim();
      if (candidate) results.push(candidate);
      start = i + 1;
    }
  }

  const tail = headerValue.slice(start).trim();
  if (tail) results.push(tail);
  return results;
}

function extractSetCookies(headers: Headers): string[] {
  const extended = headers as Headers & { getSetCookie?: () => string[] };
  if (typeof extended.getSetCookie === 'function') {
    const list = extended.getSetCookie();
    if (list.length > 0) return list;
  }
  const combined = headers.get('set-cookie');
  return combined ? splitSetCookieHeader(combined) : [];
}

function parseCookieHeaderMap(cookieHeader: string | undefined): Map<string, string> {
  const map = new Map<string, string>();
  if (!cookieHeader) return map;

  for (const part of cookieHeader.split(';')) {
    const trimmed = part.trim();
    if (!trimmed) continue;
    const eqIndex = trimmed.indexOf('=');
    if (eqIndex <= 0) continue;
    const name = trimmed.slice(0, eqIndex).trim();
    const value = trimmed.slice(eqIndex + 1).trim();
    map.set(name, value);
  }
  return map;
}

export function useAuth() {
  const user = useState<AuthUser | null>('auth_user', () => null);
  const checked = useState<boolean>('auth_checked', () => false);
  const lastAuthAt = useState<number>('auth_last_refreshed_at', () => 0);
  const isAuthenticated = computed(() => user.value !== null);
  const isAdmin = computed(() => user.value?.role === 'Admin');

  // Capture SSR event & request-scoped fetcher synchronously before any await.
  const ssrEvent = import.meta.server ? useRequestEvent() : undefined;
  const requestFetch = import.meta.server ? useRequestFetch() : $fetch;

  function getSsrCookieHeader(): string | undefined {
    if (!import.meta.server) return undefined;
    const raw = ssrEvent?.node?.req?.headers?.cookie;
    if (typeof raw === 'string') return raw;
    if (Array.isArray(raw)) return raw.join('; ');
    return undefined;
  }

  function markSessionAlive() {
    const now = Date.now();
    lastAuthAt.value = now;
    if (!import.meta.client) return;
    try {
      window.localStorage.setItem(SESSION_HINT_KEY, '1');
      window.localStorage.setItem(LAST_AUTH_AT_KEY, String(now));
    } catch {
      // Ignore storage errors in restricted browsing modes.
    }
  }

  function clearSessionHint() {
    lastAuthAt.value = 0;
    if (!import.meta.client) return;
    try {
      window.localStorage.removeItem(SESSION_HINT_KEY);
      window.localStorage.removeItem(LAST_AUTH_AT_KEY);
    } catch {
      // Ignore storage errors.
    }
  }

  function hasSessionHint(): boolean {
    if (!import.meta.client) return false;
    try {
      return window.localStorage.getItem(SESSION_HINT_KEY) === '1';
    } catch {
      return false;
    }
  }

  function getLastAuthTimestamp(): number {
    if (lastAuthAt.value > 0) return lastAuthAt.value;
    if (!import.meta.client) return 0;
    try {
      const raw = window.localStorage.getItem(LAST_AUTH_AT_KEY);
      const parsed = raw ? Number(raw) : 0;
      return Number.isFinite(parsed) ? parsed : 0;
    } catch {
      return 0;
    }
  }

  function applySsrRefreshedCookies(setCookies: string[]) {
    if (!import.meta.server || setCookies.length === 0) return;

    const nodeReq = ssrEvent?.node?.req;
    const nodeRes = ssrEvent?.node?.res;
    if (!ssrEvent || !nodeRes) return;

    const cookieMap = parseCookieHeaderMap(getSsrCookieHeader());
    const setNames = new Set<string>();

    for (const rawCookie of setCookies) {
      const firstSegment = rawCookie.split(';', 1)[0]?.trim();
      if (!firstSegment) continue;
      const eqIndex = firstSegment.indexOf('=');
      if (eqIndex <= 0) continue;

      const name = firstSegment.slice(0, eqIndex).trim();
      const value = firstSegment.slice(eqIndex + 1).trim();
      const isDeletion =
        value === '' || /max-age=0/i.test(rawCookie) || /expires=thu, 01 jan 1970/i.test(rawCookie);

      if (!isDeletion) {
        setNames.add(name);
      }
    }

    for (const rawCookie of setCookies) {
      nodeRes.appendHeader('set-cookie', rawCookie);

      const firstSegment = rawCookie.split(';', 1)[0]?.trim();
      if (!firstSegment) continue;
      const eqIndex = firstSegment.indexOf('=');
      if (eqIndex <= 0) continue;

      const name = firstSegment.slice(0, eqIndex).trim();
      const value = firstSegment.slice(eqIndex + 1).trim();
      const isDeletion =
        value === '' || /max-age=0/i.test(rawCookie) || /expires=thu, 01 jan 1970/i.test(rawCookie);

      if (isDeletion) {
        if (!setNames.has(name) && !/path=\/api\/v1\/auth/i.test(rawCookie)) {
          cookieMap.delete(name);
        }
      } else {
        cookieMap.set(name, value);
      }
    }

    if (nodeReq?.headers) {
      nodeReq.headers.cookie = Array.from(cookieMap.entries())
        .map(([k, v]) => `${k}=${v}`)
        .join('; ');
    }
  }

  async function executeRefresh(): Promise<AuthUser | null> {
    const cookieHeader = getSsrCookieHeader();
    if (import.meta.server && !cookieHeader) {
      user.value = null;
      checked.value = true;
      return null;
    }

    let capturedSetCookies: string[] = [];

    try {
      const res = await requestFetch<AuthApiResponse>('/api/v1/auth/refresh', {
        method: 'POST',
        credentials: 'include',
        headers: cookieHeader ? { cookie: cookieHeader } : undefined,
        onResponse({ response }) {
          if (import.meta.server) {
            capturedSetCookies = extractSetCookies(response.headers);
          }
        },
      });

      if (import.meta.server) {
        applySsrRefreshedCookies(capturedSetCookies);
      }

      if (res?.success && res.user) {
        user.value = res.user;
        checked.value = true;
        markSessionAlive();
        return res.user;
      }

      user.value = null;
      checked.value = true;
      clearSessionHint();
      return null;
    } catch (err: unknown) {
      const status = getErrorStatus(err);
      if (status === 401 || status === 403) {
        user.value = null;
        checked.value = true;
        clearSessionHint();
        return null;
      }

      // Transient network/server errors (e.g. phone temporarily offline) should not drop an active session.
      return null;
    }
  }

  async function refreshSession(): Promise<AuthUser | null> {
    if (import.meta.server) {
      const ctx = ssrEvent?.context as Record<string, unknown> | undefined;
      if (ctx) {
        const existing = ctx._chikadoRefreshPromise as Promise<AuthUser | null> | undefined;
        if (existing) return await existing;
        const promise = executeRefresh().finally(() => {
          delete ctx._chikadoRefreshPromise;
        });
        ctx._chikadoRefreshPromise = promise;
        return await promise;
      }
      return await executeRefresh();
    }

    if (activeClientRefresh) {
      return await activeClientRefresh;
    }

    activeClientRefresh = executeRefresh().finally(() => {
      activeClientRefresh = null;
    });
    return await activeClientRefresh;
  }

  async function fetchMe(): Promise<AuthUser | null> {
    const cookieHeader = getSsrCookieHeader();
    try {
      const me = await requestFetch<AuthUser>('/api/v1/auth/me', {
        credentials: 'include',
        headers: cookieHeader ? { cookie: cookieHeader } : undefined,
      });
      user.value = me;
      checked.value = true;
      markSessionAlive();
      return me;
    } catch (err: unknown) {
      const status = getErrorStatus(err);
      if (status === 401 || status === 403) {
        return await refreshSession();
      }

      if (!user.value) {
        checked.value = true;
      }
      return user.value;
    }
  }

  async function register(payload: {
    username: string;
    phoneNumber: string;
    password: string;
    birthDate: string;
    gender?: UserGender;
    name?: string;
  }): Promise<AuthApiResponse> {
    return await $fetch<AuthApiResponse>('/api/v1/auth/register', {
      method: 'POST',
      body: payload,
      credentials: 'include',
    });
  }

  async function verifyOtp(payload: {
    phoneNumber: string;
    code: string;
  }): Promise<AuthApiResponse> {
    const res = await $fetch<AuthApiResponse>('/api/v1/auth/verify-otp', {
      method: 'POST',
      body: payload,
      credentials: 'include',
    });
    if (res.success && res.user) {
      user.value = res.user;
      checked.value = true;
      markSessionAlive();
    }
    return res;
  }

  async function sendOtp(phoneNumber: string, purpose: 0 | 1 | 2): Promise<AuthApiResponse> {
    return await $fetch<AuthApiResponse>('/api/v1/auth/send-otp', {
      method: 'POST',
      body: { phoneNumber, purpose },
      credentials: 'include',
    });
  }

  async function loginWithPassword(payload: {
    identifier: string;
    password: string;
  }): Promise<AuthApiResponse> {
    const res = await $fetch<AuthApiResponse>('/api/v1/auth/login', {
      method: 'POST',
      body: payload,
      credentials: 'include',
    });
    if (res.success && res.user) {
      user.value = res.user;
      checked.value = true;
      markSessionAlive();
    }
    return res;
  }

  async function loginAdminWithPassword(payload: {
    identifier: string;
    password: string;
  }): Promise<AuthApiResponse> {
    const res = await $fetch<AuthApiResponse>('/api/v1/admin/auth/login', {
      method: 'POST',
      body: payload,
      credentials: 'include',
    });
    if (res.success && res.user) {
      user.value = res.user;
      checked.value = true;
      markSessionAlive();
    }
    return res;
  }

  async function loginWithOtp(payload: {
    phoneNumber: string;
    code: string;
  }): Promise<AuthApiResponse> {
    const res = await $fetch<AuthApiResponse>('/api/v1/auth/login-otp', {
      method: 'POST',
      body: payload,
      credentials: 'include',
    });
    if (res.success && res.user) {
      user.value = res.user;
      checked.value = true;
      markSessionAlive();
    }
    return res;
  }

  async function resetPassword(payload: {
    phoneNumber: string;
    code: string;
    newPassword: string;
  }): Promise<AuthApiResponse> {
    return await $fetch<AuthApiResponse>('/api/v1/auth/reset-password', {
      method: 'POST',
      body: payload,
      credentials: 'include',
    });
  }

  async function logout(): Promise<void> {
    try {
      await $fetch('/api/v1/auth/logout', {
        method: 'POST',
        credentials: 'include',
      });
    } finally {
      user.value = null;
      checked.value = true;
      clearSessionHint();
      useState<unknown[]>('notifications_list', () => []).value = [];
      useState<boolean>('notifications_loaded', () => false).value = false;
      useState<boolean>('notifications_fetching', () => false).value = false;
      useState<number>('notifications_last_fetched', () => 0).value = 0;
      useState<unknown[]>('contacts_list', () => []).value = [];
      useState<boolean>('contacts_loaded', () => false).value = false;
    }
  }

  return {
    user,
    checked,
    isAuthenticated,
    isAdmin,
    fetchMe,
    refreshSession,
    hasSessionHint,
    getLastAuthTimestamp,
    register,
    verifyOtp,
    sendOtp,
    loginWithPassword,
    loginAdminWithPassword,
    loginWithOtp,
    resetPassword,
    logout,
  };
}
