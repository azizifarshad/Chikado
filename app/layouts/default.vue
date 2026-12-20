<script lang="ts" setup>
import IconBell from '~icons/mdi/bell-outline'
import IconFeedback from '~icons/mdi/message-text-outline'
import IconShield from '~icons/mdi/shield-account-outline'
import { useNotifications } from '~/composables/useNotifications'

const { unreadCount } = useNotifications()
const auth = useAuth()
const adminUrl = useRuntimeConfig().public.adminUrl
const openingAdmin = ref(false)

async function handleOpenAdmin() {
  if (openingAdmin.value) return
  openingAdmin.value = true
  try {
    // Migrate/refresh session cookies onto shared domain (.chikado.fun) so admin opens already authenticated.
    await auth.refreshSession().catch(() => null)
  } finally {
    openingAdmin.value = false
    window.location.assign(adminUrl)
  }
}
</script>

<template>
  <div
    class="flex min-h-screen flex-col bg-background-primary text-primary-500 transition-colors duration-300"
  >
    <!-- NAVBAR -->
    <header
      class="sticky top-0 z-40 border-b border-box-300 bg-box-primary/90 backdrop-blur-md shadow-sm"
    >
      <div
        class="mx-auto flex h-16 max-w-7xl items-center justify-between px-4 sm:px-6 lg:px-8"
      >
        <div class="flex items-center gap-6">
          <NuxtLink
            to="/"
            class="flex items-center transition hover:opacity-90"
          >
            <BrandLogo />
          </NuxtLink>

          <!-- Desktop Navigation -->
          <nav class="hidden items-center gap-1 sm:gap-2 md:flex">
            <template v-if="auth.isAuthenticated.value">
              <NuxtLink
                to="/"
                class="rounded-full px-3.5 py-1.5 text-sm font-medium text-primary-400 transition-colors hover:bg-box-secondary hover:text-primary-600"
                active-class="!bg-box-secondary !text-accent-500 !font-semibold"
              >
                خانه
              </NuxtLink>

              <NuxtLink
                to="/contacts"
                class="rounded-full px-3.5 py-1.5 text-sm font-medium text-primary-400 transition-colors hover:bg-box-secondary hover:text-primary-600"
                active-class="!bg-box-secondary !text-accent-500 !font-semibold"
              >
                مخاطبین
              </NuxtLink>

              <NuxtLink
                to="/calendar"
                class="rounded-full px-3.5 py-1.5 text-sm font-medium text-primary-400 transition-colors hover:bg-box-secondary hover:text-primary-600"
                active-class="!bg-box-secondary !text-accent-500 !font-semibold"
              >
                تقویم
              </NuxtLink>
            </template>

            <NuxtLink
              to="/about"
              class="whitespace-nowrap rounded-full px-3.5 py-1.5 text-sm font-medium text-primary-400 transition-colors hover:bg-box-secondary hover:text-primary-600"
              active-class="!bg-box-secondary !text-accent-500 !font-semibold"
            >
              درباره ما
            </NuxtLink>
          </nav>
        </div>

        <div class="flex items-center gap-2 sm:gap-3">
          <!-- Notification Bell -->
          <NuxtLink
            v-if="auth.isAuthenticated.value"
            to="/notifications"
            class="relative flex h-9 w-9 cursor-pointer items-center justify-center rounded-full border border-box-300 bg-box-secondary text-primary-500 transition-all duration-300 hover:scale-105 active:scale-95 hover:text-primary-700"
            title="اعلان‌ها"
            aria-label="اعلان‌ها"
          >
            <IconBell class="h-5 w-5" />
            <span
              v-if="unreadCount > 0"
              class="absolute -top-1 -right-1 flex h-4 min-w-4 items-center justify-center rounded-full bg-accent-500 px-1 text-[10px] font-bold text-white shadow"
            >
              {{ unreadCount > 9 ? '+9' : unreadCount }}
            </span>
          </NuxtLink>

          <!-- Theme Toggle -->
          <ThemeToggle />

          <template v-if="auth.isAuthenticated.value">
            <span class="hidden whitespace-nowrap sm:inline text-xs font-medium text-primary-500">
              {{ auth.user.value?.name }}
            </span>
            <a
              v-if="auth.isAdmin.value"
              :href="adminUrl"
              class="inline-flex cursor-pointer items-center gap-1.5 whitespace-nowrap rounded-xl border border-accent-500/40 bg-accent-500/10 px-2.5 sm:px-3.5 py-2 text-xs font-semibold text-accent-500 shadow-sm transition-all duration-200 hover:bg-accent-500/20 active:scale-95"
              :class="{ 'pointer-events-none opacity-60': openingAdmin }"
              title="مدیریت"
              @click.prevent="handleOpenAdmin"
            >
              <IconShield class="h-4 w-4 shrink-0" />
              <span>{{ openingAdmin ? 'در حال ورود...' : 'مدیریت' }}</span>
            </a>
            <NuxtLink
              v-else
              to="/feedback"
              class="inline-flex items-center gap-1.5 rounded-xl border border-box-300 bg-box-secondary px-2.5 sm:px-3.5 py-2 text-[11px] sm:text-xs font-semibold text-primary-600 shadow-sm transition-all duration-200 hover:bg-box-tertiary active:scale-95"
              active-class="!border-accent-500/40 !bg-accent-500/10 !text-accent-500"
              title="بازخورد و نظرات"
            >
              <IconFeedback class="h-4 w-4 shrink-0" />
              <span class="whitespace-nowrap">بازخورد و نظرات</span>
            </NuxtLink>
          </template>
          <NuxtLink
            v-else
            to="/login"
            class="rounded-xl bg-accent-500 px-4 py-2 text-sm font-semibold text-white shadow-sm transition-all duration-200 hover:bg-accent-600 hover:opacity-95 active:scale-95"
          >
            ورود
          </NuxtLink>
        </div>
      </div>
    </header>

    <!-- MAIN CONTENT -->
    <main
      class="flex w-full flex-1 flex-col bg-background-secondary"
    >
      <slot />
    </main>
  </div>
</template>
