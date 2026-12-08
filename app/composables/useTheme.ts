import { computed } from 'vue';

type Theme = 'light' | 'dark';

const THEME_KEY = 'chikado-theme';
const THEME_COOKIE_MAX_AGE = 60 * 60 * 24 * 365;

function normalizeTheme(value: unknown): Theme {
  return value === 'dark' ? 'dark' : 'light';
}

function applyThemeToDom(value: Theme) {
  if (!import.meta.client) {
    return;
  }

  const root = document.documentElement;
  root.classList.toggle('dark', value === 'dark');

  const themeMeta = document.querySelector('meta[name="theme-color"]');
  if (themeMeta) {
    themeMeta.setAttribute('content', value === 'dark' ? '#050506' : '#ffffff');
  }
}

/**
 * Shared light/dark theme state backed by an SSR-readable cookie and localStorage.
 */
export function useTheme() {
  const themeCookie = useCookie<string | null | undefined>(THEME_KEY, {
    maxAge: THEME_COOKIE_MAX_AGE,
    path: '/',
    sameSite: 'lax',
  });

  const theme = useState<Theme>(THEME_KEY, () => normalizeTheme(themeCookie.value));
  const isDark = computed(() => theme.value === 'dark');

  function syncTheme(value: Theme) {
    theme.value = value;
    themeCookie.value = value;

    if (!import.meta.client) {
      return;
    }

    try {
      localStorage.setItem(THEME_KEY, value);
    } catch {
      // Ignore storage quota or private-browsing errors
    }

    applyThemeToDom(value);
  }

  function resolveClientTheme(): Theme {
    if (themeCookie.value === 'dark' || themeCookie.value === 'light') {
      return themeCookie.value;
    }

    try {
      const stored = localStorage.getItem(THEME_KEY);
      if (stored === 'dark' || stored === 'light') {
        return stored;
      }
    } catch {
      // Ignore storage access errors
    }

    return document.documentElement.classList.contains('dark') ? 'dark' : 'light';
  }

  function initTheme() {
    if (!import.meta.client) {
      return;
    }

    syncTheme(resolveClientTheme());
  }

  function toggleTheme() {
    syncTheme(theme.value === 'dark' ? 'light' : 'dark');
  }

  return { theme, isDark, toggleTheme, initTheme };
}
