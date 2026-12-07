<script lang="ts" setup>
import IconShield from '~icons/mdi/shield-account-outline';
import IconUsers from '~icons/mdi/account-group-outline';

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
              class="inline-flex items-center gap-1 rounded-full border border-accent-500/30 bg-accent-500/10 px-2.5 py-0.5 text-[11px] font-bold text-accent-500"
            >
              <IconShield class="h-3.5 w-3.5" />
              <span>پنل مدیریت</span>
            </span>
          </NuxtLink>

          <nav v-if="isAdminSession" class="hidden items-center gap-1.5 md:flex">
            <NuxtLink
              to="/"
              class="inline-flex items-center gap-1.5 rounded-full px-3.5 py-1.5 text-sm font-medium text-primary-400 transition-colors hover:bg-box-secondary hover:text-primary-600"
              active-class="!bg-box-secondary !text-accent-500 !font-semibold"
            >
              <IconUsers class="h-4 w-4" />
              <span>مدیریت کاربران</span>
            </NuxtLink>
          </nav>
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
              <span class="text-xs font-semibold text-primary-600">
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
