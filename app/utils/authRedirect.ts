const AUTH_PATHS = new Set(['/login', '/register', '/forget']);

/**
 * Accepts only same-origin relative paths and blocks auth-page redirect loops.
 */
export function sanitizeRedirectPath(raw: unknown): string | null {
  if (typeof raw !== 'string') return null;
  const trimmed = raw.trim();
  if (!trimmed.startsWith('/') || trimmed.startsWith('//')) {
    return null;
  }

  const pathOnly = trimmed.split('?')[0]?.split('#')[0] ?? '';
  if (!pathOnly || AUTH_PATHS.has(pathOnly)) {
    return null;
  }

  return trimmed;
}

export function resolvePostAuthRedirect(raw: unknown): string {
  return sanitizeRedirectPath(raw) ?? '/';
}

export function buildAuthRoute(
  path: '/login' | '/register' | '/forget',
  redirectRaw?: unknown,
  extraQuery?: Record<string, string>
) {
  const safeRedirect = sanitizeRedirectPath(redirectRaw);
  const query: Record<string, string> = { ...(extraQuery ?? {}) };
  if (safeRedirect) {
    query.redirect = safeRedirect;
  }
  return Object.keys(query).length > 0 ? { path, query } : path;
}

export function isProfileInviteRedirect(raw: unknown): boolean {
  const safeRedirect = sanitizeRedirectPath(raw);
  return Boolean(safeRedirect && safeRedirect.startsWith('/users/'));
}
