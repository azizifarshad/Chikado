<script lang="ts" setup>
import IconShield from '~icons/mdi/shield-account-outline';

const auth = useAuth();
const isAdminSession = computed(() => auth.isAuthenticated.value && auth.isAdmin.value);

async function handleLogout() {
  await auth.logout();
  await navigateTo('/login', { replace: true });
}
</script>

<template>
  <div
    class="flex min-h-screen flex-col bg-background-primary text-primary-500 transition-colors duration-300"
  >
    <!-- ADMIN NAVBAR -->
    <header
      class="sticky top-0 z-40 border-b border-box-300 bg-box-primary/95 backdrop-blur-md shadow-sm"
    >
      <div
        class="mx-auto flex h-16 max-w-7xl items-center justify-between px-4 sm:px-6 lg:px-8"
      >
        <div class="flex items-center gap-4 sm:gap-6">
          <NuxtLink
            :to="isAdminSession ? '/' : '/login'"
            class="flex items-center gap-2.5 transition hover:opacity-90"
          >
            <BrandLogo />
            <span
              class="inline-flex shrink-0 items-center gap-1 whitespace-nowrap rounded-full border border-accent-500/30 bg-accent-500/10 px-2.5 py-0.5 text-[11px] font-bold text-accent-500"
            >
              <IconShield class="h-3.5 w-3.5 shrink-0" />
              <span>پنل مدیریت</span>
            </span>
          </NuxtLink>
        </div>

        <div class="flex items-center gap-2 sm:gap-3">
          <ThemeToggle />

          <template v-if="isAdminSession">
            <div
              class="hidden sm:flex items-center gap-2 rounded-full border border-box-300 bg-box-secondary px-2.5 py-1"
            >
              <img
                v-if="auth.user.value?.avatar"
                :src="auth.user.value.avatar"
                :alt="auth.user.value.name"
                class="h-6 w-6 rounded-full border border-box-300 object-cover"
              />
              <span class="whitespace-nowrap text-xs font-semibold text-primary-600">
                {{ auth.user.value?.name }}
              </span>
            </div>

            <button
              type="button"
              class="cursor-pointer rounded-xl border border-box-300 bg-box-secondary px-3 py-2 text-xs font-semibold text-primary-600 shadow-sm transition-all duration-200 hover:bg-box-tertiary active:scale-95"
              @click="handleLogout"
            >
              خروج
            </button>
          </template>
        </div>
      </div>
    </header>

    <!-- MAIN CONTENT -->
    <main class="flex w-full flex-1 flex-col bg-background-secondary">
      <slot />
    </main>
  </div>
</template>
