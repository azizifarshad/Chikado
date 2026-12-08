import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import tailwindcss from '@tailwindcss/vite';
import Icons from 'unplugin-icons/nuxt';

const rootDir = dirname(fileURLToPath(import.meta.url));
const isAdminApp = process.env.NUXT_APP_TARGET === 'admin';

export default defineNuxtConfig({
  compatibilityDate: '2025-07-15',

  app: {
    head: {
      htmlAttrs: {
        lang: 'fa',
        dir: 'rtl',
      },
      title: isAdminApp ? 'پنل مدیریت چیکادو | Chikado Admin' : 'چیکادو | Chikado',
      meta: isAdminApp
        ? [
            {
              name: 'viewport',
              content: 'width=device-width, initial-scale=1, viewport-fit=cover',
            },
            {
              name: 'theme-color',
              content: '#ffffff',
            },
            {
              name: 'robots',
              content: 'noindex, nofollow',
            },
          ]
        : [
            {
              name: 'viewport',
              content: 'width=device-width, initial-scale=1, viewport-fit=cover',
            },
            {
              name: 'theme-color',
              content: '#ffffff',
            },
            { name: 'apple-mobile-web-app-capable', content: 'yes' },
            { name: 'mobile-web-app-capable', content: 'yes' },
            { name: 'apple-mobile-web-app-status-bar-style', content: 'default' },
            { name: 'apple-mobile-web-app-title', content: 'Chikado' },
          ],
      link: isAdminApp
        ? [
            { rel: 'icon', type: 'image/x-icon', href: '/favicon.ico' },
            { rel: 'icon', type: 'image/png', sizes: '32x32', href: '/favicon-32x32.png' },
            { rel: 'icon', type: 'image/png', sizes: '16x16', href: '/favicon-16x16.png' },
          ]
        : [
            { rel: 'icon', type: 'image/x-icon', href: '/favicon.ico' },
            { rel: 'icon', type: 'image/png', sizes: '32x32', href: '/favicon-32x32.png' },
            { rel: 'icon', type: 'image/png', sizes: '16x16', href: '/favicon-16x16.png' },
            { rel: 'apple-touch-icon', sizes: '180x180', href: '/apple-touch-icon.png' },
            { rel: 'manifest', href: '/manifest.webmanifest' },
          ],
    },
  },

  future: {
    compatibilityVersion: 4,
  },

  runtimeConfig: {
    apiInternalBase: process.env.NUXT_API_INTERNAL_BASE || 'http://localhost:8080',
    public: {
      apiBase: process.env.NUXT_PUBLIC_API_BASE || 'http://localhost:8080',
      adminUrl: process.env.NUXT_PUBLIC_ADMIN_URL || 'http://127.0.0.1:3001',
      webUrl: process.env.NUXT_PUBLIC_WEB_URL || 'http://127.0.0.1:3000',
      appTarget: isAdminApp ? 'admin' : 'web',
    },
  },

  hooks: {
    'pages:extend'(pages) {
      if (!isAdminApp) {
        return;
      }

      pages.splice(0, pages.length);
      pages.push(
        {
          name: 'admin-dashboard',
          path: '/',
          file: resolve(rootDir, 'app/admin/pages/index.vue'),
        },
        {
          name: 'admin-login',
          path: '/login',
          file: resolve(rootDir, 'app/admin/pages/login.vue'),
        },
        {
          name: 'admin-legacy-redirect',
          path: '/admin',
          redirect: '/',
        }
      );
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
