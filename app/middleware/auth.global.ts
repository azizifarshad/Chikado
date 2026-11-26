const PUBLIC_ROUTES = new Set(['/login', '/register', '/forget', '/about']);

export default defineNuxtRouteMiddleware(async (to) => {
  const auth = useAuth();
  if (!auth.user.value && !auth.checked.value) {
    await auth.fetchMe();
  }

  const isPublic = PUBLIC_ROUTES.has(to.path);
  if (!auth.isAuthenticated.value && !isPublic) {
    return navigateTo('/login', { replace: true });
  }

  if (auth.isAuthenticated.value && (to.path === '/login' || to.path === '/register')) {
    return navigateTo('/', { replace: true });
  }
});
