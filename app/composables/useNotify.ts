import type { TYPE as ToastType, useToast } from 'vue-toastification';

type ToastClient = ReturnType<typeof useToast>;

export function useNotify() {
  const getToast = (): ToastClient | null => {
    if (!import.meta.client) {
      return null;
    }

    const nuxtApp = useNuxtApp();
    return (nuxtApp.$toast as ToastClient | undefined) ?? null;
  };

  const success = (message: string, options?: Record<string, unknown>): void => {
    getToast()?.success(message, options);
  };

  const error = (message: string, options?: Record<string, unknown>): void => {
    getToast()?.error(message, options);
  };

  const warning = (message: string, options?: Record<string, unknown>): void => {
    getToast()?.warning(message, options);
  };

  const info = (message: string, options?: Record<string, unknown>): void => {
    getToast()?.info(message, options);
  };

  const show = (
    message: string,
    type: ToastType = 'default' as ToastType,
    options?: Record<string, unknown>
  ): void => {
    getToast()?.(message, {
      type,
      ...options,
    });
  };

  return {
    success,
    error,
    warning,
    info,
    show,
  };
}
