import { useToast, TYPE } from 'vue-toastification';

export function useNotify() {
  const toast = useToast();

  const success = (message: string, options?: Record<string, unknown>): void => {
    toast.success(message, options);
  };

  const error = (message: string, options?: Record<string, unknown>): void => {
    toast.error(message, options);
  };

  const warning = (message: string, options?: Record<string, unknown>): void => {
    toast.warning(message, options);
  };

  const info = (message: string, options?: Record<string, unknown>): void => {
    toast.info(message, options);
  };

  const show = (
    message: string,
    type: TYPE = TYPE.DEFAULT,
    options?: Record<string, unknown>
  ): void => {
    toast(message, {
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
