import Toast, { POSITION, useToast } from 'vue-toastification';
import 'vue-toastification/dist/index.css';

export default defineNuxtPlugin((nuxtApp) => {
  nuxtApp.vueApp.use(Toast, {
    rtl: true,
    position: POSITION.TOP_LEFT,
    timeout: 4000,
  });

  return {
    provide: {
      toast: useToast(),
    },
  };
});
