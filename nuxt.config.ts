import tailwindcss from '@tailwindcss/vite';
import Icons from 'unplugin-icons/nuxt';

export default defineNuxtConfig({
  compatibilityDate: '2025-07-15',

  future: {
    compatibilityVersion: 4,
  },

  devtools: {
    enabled: true,
  },

  typescript: {
    strict: true,
  },

  css: ['~/assets/css/style.css'],

  vite: {
    plugins: [
      tailwindcss(),
    ],
  },

  modules: [
    Icons,
  ],
});
