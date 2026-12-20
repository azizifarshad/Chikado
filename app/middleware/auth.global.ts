import { buildAuthRoute, resolvePostAuthRedirect } from '~/utils/authRedirect';

const PUBLIC_ROUTES = new Set(['/login', '/register', '/forget', '/about']);
const GUEST_ACCESSIBLE_USER_ROUTE_RE = /^\/users\/[^/]+(?:\/wishlist(?:\/[^/]+)?)?$/;

export default defineNuxtRouteMiddleware(async (to) => {
  const isAdminApp = useRuntimeConfig().public.appTarget === 'admin';
  const auth = useAuth();
  if (!auth.user.value && !auth.checked.value) {
    await auth.fetchMe();
  }

  if (isAdminApp) {
    if (auth.isAuthenticated.value && !auth.isAdmin.value) {
      await auth.logout();
      if (to.path !== '/login') {
        return navigateTo('/login', { replace: true });
      }
      return;
    }

    if (!auth.isAuthenticated.value && to.path !== '/login') {
      return navigateTo('/login', { replace: true });
    }

    if (auth.isAuthenticated.value && auth.isAdmin.value && to.path === '/login') {
      return navigateTo('/', { replace: true });
    }

    return;
  }

  const isPublic = PUBLIC_ROUTES.has(to.path) || GUEST_ACCESSIBLE_USER_ROUTE_RE.test(to.path);
  if (!auth.isAuthenticated.value && !isPublic) {
    // Keep PWA start_url ('/') returning 200 OK during unauthenticated SSR, and
    // let initial SSR hydration mount '/' cleanly before index.vue redirects to /login
    // so Vue doesn't hydrate /login on top of the '/' loading spinner DOM.
    const nuxtApp = useNuxtApp();
    if (to.path === '/' && (import.meta.server || (nuxtApp.isHydrating && nuxtApp.payload.serverRendered))) {
      return;
    }
    return navigateTo(buildAuthRoute('/login', to.fullPath), { replace: true });
  }

  if (auth.isAuthenticated.value && (to.path === '/login' || to.path === '/register')) {
    return navigateTo(resolvePostAuthRedirect(to.query.redirect), { replace: true });
  }
});
