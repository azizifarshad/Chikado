import tailwindcss from '@tailwindcss/vite';
import Icons from 'unplugin-icons/nuxt';

export default defineNuxtConfig({
  compatibilityDate: '2025-07-15',

  future: {
    compatibilityVersion: 4,
  },

  runtimeConfig: {
    apiInternalBase: process.env.NUXT_API_INTERNAL_BASE || 'http://localhost:8080',
    public: {
      apiBase: process.env.NUXT_PUBLIC_API_BASE || 'http://localhost:8080',
    },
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
