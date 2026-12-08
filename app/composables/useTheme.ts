import { computed, nextTick } from 'vue';

type Theme = 'light' | 'dark';

const THEME_KEY = 'chikado-theme';
const THEME_COOKIE_MAX_AGE = 60 * 60 * 24 * 365;

interface ViewTransitionLike {
  finished: Promise<void>;
}

let osThemeListenerBound = false;

function isValidTheme(value: unknown): value is Theme {
  return value === 'dark' || value === 'light';
}

function normalizeTheme(value: unknown): Theme {
  return value === 'dark' ? 'dark' : 'light';
}

function getSystemTheme(): Theme {
  if (!import.meta.client || typeof window.matchMedia !== 'function') {
    return 'light';
  }
  return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
}

function getStoredTheme(): Theme | null {
  if (!import.meta.client) {
    return null;
  }

  try {
    const stored = localStorage.getItem(THEME_KEY);
    return isValidTheme(stored) ? stored : null;
  } catch {
    return null;
  }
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

function setRevealOriginFromLeftEdge(triggerEl?: HTMLElement | null) {
  if (!import.meta.client) {
    return;
  }

  const root = document.documentElement;
  const rect = triggerEl?.getBoundingClientRect();
  // Always originate from the viewport's left edge, vertically aligned with the toggle button.
  const x = 0;
  const y = rect ? rect.top + rect.height / 2 : 0;
  const endRadius = Math.hypot(
    Math.max(x, window.innerWidth - x),
    Math.max(y, window.innerHeight - y)
  );

  root.style.setProperty('--x', `${x}px`);
  root.style.setProperty('--y', `${Math.round(y)}px`);
  root.style.setProperty('--r', `${Math.ceil(endRadius)}px`);
}

/**
 * Shared light/dark theme state backed by an SSR-readable cookie, localStorage,
 * OS prefers-color-scheme fallback, and View Transitions left-edge circular reveal.
 */
export function useTheme() {
  const themeCookie = useCookie<string | null | undefined>(THEME_KEY, {
    maxAge: THEME_COOKIE_MAX_AGE,
    path: '/',
    sameSite: 'lax',
  });

  const theme = useState<Theme>(THEME_KEY, () => normalizeTheme(themeCookie.value));
  const isDark = computed(() => theme.value === 'dark');

  function persistAndApplyTheme(value: Theme) {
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

  function resolveSavedClientTheme(): Theme | null {
    if (isValidTheme(themeCookie.value)) {
      return themeCookie.value;
    }

    return getStoredTheme();
  }

  function initTheme() {
    if (!import.meta.client) {
      return;
    }

    const saved = resolveSavedClientTheme();
    if (saved) {
      persistAndApplyTheme(saved);
    } else {
      const osTheme = getSystemTheme();
      theme.value = osTheme;
      applyThemeToDom(osTheme);
    }

    if (!osThemeListenerBound && typeof window.matchMedia === 'function') {
      osThemeListenerBound = true;
      const mediaQuery = window.matchMedia('(prefers-color-scheme: dark)');
      const handleOsThemeChange = (event: MediaQueryListEvent) => {
        if (resolveSavedClientTheme()) {
          return;
        }
        const nextTheme: Theme = event.matches ? 'dark' : 'light';
        theme.value = nextTheme;
        applyThemeToDom(nextTheme);
      };

      if (typeof mediaQuery.addEventListener === 'function') {
        mediaQuery.addEventListener('change', handleOsThemeChange);
      }
    }
  }

  function toggleTheme(triggerEl?: HTMLElement | null) {
    const next: Theme = theme.value === 'dark' ? 'light' : 'dark';

    if (!import.meta.client) {
      persistAndApplyTheme(next);
      return;
    }

    const prefersReducedMotion =
      typeof window.matchMedia === 'function' &&
      window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    const docWithTransition = document as Document & {
      startViewTransition?: (updateCallback: () => void | Promise<void>) => ViewTransitionLike;
    };

    if (prefersReducedMotion || typeof docWithTransition.startViewTransition !== 'function') {
      persistAndApplyTheme(next);
      return;
    }

    setRevealOriginFromLeftEdge(triggerEl);

    const root = document.documentElement;
    root.classList.add('theme-transitioning');

    try {
      const transition = docWithTransition.startViewTransition(async () => {
        persistAndApplyTheme(next);
        await nextTick();
      });

      void transition.finished
        .catch(() => {
          // Ignore aborted transition errors on rapid clicks
        })
        .finally(() => {
          root.classList.remove('theme-transitioning');
        });
    } catch {
      root.classList.remove('theme-transitioning');
      persistAndApplyTheme(next);
    }
  }

  return { theme, isDark, toggleTheme, initTheme };
}
