import { ref, watch } from 'vue';

type Theme = 'light' | 'dark';

const STORAGE_KEY = 'chikado-theme';

const theme = ref<Theme>('light');

function applyTheme(value: Theme) {
  const root = document.documentElement;
  if (value === 'dark') {
    root.classList.add('dark');
  } else {
    root.classList.remove('dark');
  }
}

export function useTheme() {
  function initTheme() {
    const stored = localStorage.getItem(STORAGE_KEY) as Theme | null;
    const prefersDark = globalThis.matchMedia(
      '(prefers-color-scheme: dark)'
    ).matches;
    theme.value = stored ?? (prefersDark ? 'dark' : 'light');
    applyTheme(theme.value);
  }

  function toggleTheme() {
    theme.value = theme.value === 'light' ? 'dark' : 'light';
  }

  watch(theme, (val) => {
    applyTheme(val);
    localStorage.setItem(STORAGE_KEY, val);
  });

  const isDark = ref(false);
  watch(
    theme,
    (val) => {
      isDark.value = val === 'dark';
    },
    { immediate: true }
  );

  return { theme, isDark, toggleTheme, initTheme };
}
