import type { UseFetchOptions } from 'nuxt/app';
import { buildAuthRoute } from '~/utils/authRedirect';

const PUBLIC_AUTH_ROUTES = new Set(['/login', '/register', '/forget', '/about']);

const NON_REFRESHABLE_API_PATHS = [
  '/api/v1/auth/login',
  '/api/v1/auth/login-otp',
  '/api/v1/auth/register',
  '/api/v1/auth/verify-otp',
  '/api/v1/auth/send-otp',
  '/api/v1/auth/reset-password',
  '/api/v1/auth/refresh',
  '/api/v1/auth/logout',
];

function extractRequestUrl(request: unknown): string {
  if (typeof request === 'string') return request;
  if (request && typeof request === 'object' && 'url' in request) {
    return String((request as { url: unknown }).url);
  }
  return '';
}

function getHttpStatus(err: unknown): number | undefined {
  if (!err || typeof err !== 'object') return undefined;
  const e = err as {
    statusCode?: number;
    status?: number;
    response?: { status?: number };
  };
  return e.statusCode ?? e.status ?? e.response?.status;
}

function shouldAttemptRefresh(url: string): boolean {
  if (!url.startsWith('/api/v1/')) return false;
  return !NON_REFRESHABLE_API_PATHS.some((path) => url.startsWith(path));
}

function readSsrCookieHeader(ssrEvent: ReturnType<typeof useRequestEvent>): string | undefined {
  const raw = ssrEvent?.node?.req?.headers?.cookie;
  if (typeof raw === 'string') return raw;
  if (Array.isArray(raw)) return raw.join('; ');
  return undefined;
}

function createBoundApiFetch(
  auth: ReturnType<typeof useAuth>,
  ssrEvent: ReturnType<typeof useRequestEvent> | undefined,
  baseFetch: typeof $fetch
) {
  function withCookieHeaders<T extends Record<string, unknown>>(options?: T): T {
    const base = { ...(options ?? {}) } as T & {
      credentials?: RequestCredentials;
      headers?: Record<string, string>;
    };
    if (!base.credentials) {
      base.credentials = 'include';
    }
    if (import.meta.server) {
      const cookie = readSsrCookieHeader(ssrEvent);
      if (cookie) {
        base.headers = {
          ...(base.headers ?? {}),
          cookie,
        };
      }
    }
    return base;
  }

  return async function boundFetch<T>(
    request: Parameters<typeof $fetch<T>>[0],
    options?: Parameters<typeof $fetch<T>>[1]
  ): Promise<T> {
    const url = extractRequestUrl(request);

    try {
      return await baseFetch<T>(request, withCookieHeaders(options as Record<string, unknown>));
    } catch (err: unknown) {
      if (getHttpStatus(err) !== 401 || !shouldAttemptRefresh(url)) {
        throw err;
      }

      const refreshed = await auth.refreshSession();
      if (!refreshed) {
        if (import.meta.client && !auth.isAuthenticated.value) {
          const currentPath = window.location.pathname;
          if (!PUBLIC_AUTH_ROUTES.has(currentPath)) {
            const fullPath = `${currentPath}${window.location.search}${window.location.hash}`;
            void navigateTo(buildAuthRoute('/login', fullPath), { replace: true });
          }
        }
        throw err;
      }

      return await baseFetch<T>(request, withCookieHeaders(options as Record<string, unknown>));
    }
  };
}

/**
 * Performs an API fetch that transparently refreshes expired access tokens on 401
 * and retries the request once before failing.
 */
export async function apiFetch<T>(
  request: Parameters<typeof $fetch<T>>[0],
  options?: Parameters<typeof $fetch<T>>[1]
): Promise<T> {
  // Capture Nuxt composables synchronously before any await so SSR AsyncLocalStorage stays intact.
  const auth = useAuth();
  const ssrEvent = import.meta.server ? useRequestEvent() : undefined;
  const baseFetch = import.meta.server ? useRequestFetch() : $fetch;
  const bound = createBoundApiFetch(auth, ssrEvent, baseFetch);
  return await bound<T>(request, options);
}

/**
 * Nuxt useFetch wrapper backed by apiFetch for seamless SSR + client 401 token refresh.
 */
export function useApiFetch<T>(
  request: string | (() => string),
  options?: UseFetchOptions<T>
) {
  const auth = useAuth();
  const ssrEvent = import.meta.server ? useRequestEvent() : undefined;
  const baseFetch = import.meta.server ? useRequestFetch() : $fetch;
  const boundFetch = createBoundApiFetch(auth, ssrEvent, baseFetch);
  const headers = import.meta.server ? useRequestHeaders(['cookie']) : undefined;

  return useFetch<T>(request, {
    credentials: 'include',
    headers,
    ...options,
    $fetch: boundFetch as unknown as UseFetchOptions<T>['$fetch'],
  });
}
