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
              name: 'robots',
              content: 'noindex, nofollow',
            },
          ]
        : [
            {
              name: 'viewport',
              content: 'width=device-width, initial-scale=1, viewport-fit=cover',
            },
            { name: 'apple-mobile-web-app-capable', content: 'yes' },
            { name: 'mobile-web-app-capable', content: 'yes' },
            { name: 'apple-mobile-web-app-status-bar-style', content: 'default' },
            { name: 'apple-mobile-web-app-title', content: 'Chikado' },
          ],
      script: [
        {
          // Apply saved theme synchronously before first paint, falling back to OS preference without writing storage.
          innerHTML:
            "(function(){try{var k='chikado-theme';var m=document.cookie.match(/(?:^|;\\s*)chikado-theme=([^;]+)/);var c=m?decodeURIComponent(m[1]):null;var s=null;try{s=localStorage.getItem(k);}catch(e){}var os=(window.matchMedia&&window.matchMedia('(prefers-color-scheme: dark)').matches)?'dark':'light';var t=(c==='dark'||c==='light')?c:((s==='dark'||s==='light')?s:os);var r=document.documentElement;if(t==='dark'){r.classList.add('dark');}else{r.classList.remove('dark');}var tm=document.querySelector('meta[name=\"theme-color\"]');if(tm){tm.setAttribute('content',t==='dark'?'#050506':'#ffffff');}if((c==='dark'||c==='light')&&c!==s){try{localStorage.setItem(k,c);}catch(e){}}else if((s==='dark'||s==='light')&&c!==s){document.cookie=k+'='+s+'; path=/; max-age=31536000; samesite=lax';}}catch(e){}})();",
        },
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
