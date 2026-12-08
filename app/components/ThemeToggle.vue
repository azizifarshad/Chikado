<script lang="ts" setup>
const { isDark, toggleTheme } = useTheme();
const toggleButton = ref<HTMLButtonElement | null>(null);

function handleToggle() {
  toggleTheme(toggleButton.value);
}
</script>

<template>
  <button
    ref="toggleButton"
    type="button"
    dir="ltr"
    role="switch"
    :aria-checked="isDark"
    :aria-label="isDark ? 'تغییر به تم روشن' : 'تغییر به تم تیره'"
    :title="isDark ? 'تغییر به تم روشن' : 'تغییر به تم تیره'"
    class="relative isolate h-9 w-[4.5rem] flex-shrink-0 cursor-pointer overflow-hidden rounded-full ring-1 ring-inset ring-black/10 transition-[transform,background-color] duration-500 hover:scale-105 active:scale-95 dark:ring-white/15"
    :class="isDark ? 'bg-[#1e1d2a]' : 'bg-[#5e9ae3]'"
    @click="handleToggle"
  >
    <span
      class="pointer-events-none absolute top-0 left-0 block h-[400px] w-[800px] origin-top-left scale-[0.09]"
      aria-hidden="true"
    >
      <!-- Light mode artwork from Figma node 1:185 -->
      <span
        class="absolute top-[-127.42px] left-[-438px] block h-[678.769px] w-[1379.486px] transition-all duration-500 ease-out"
        :class="isDark ? 'translate-x-[260px] opacity-0' : 'translate-x-0 opacity-100'"
      >
        <span class="absolute inset-[0_-0.43%_0_0] block">
          <img
            src="/images/theme-toggle-sun.svg"
            alt=""
            class="block size-full max-w-none select-none"
            draggable="false"
          />
        </span>
      </span>

      <!-- Dark mode artwork from Figma node 1:218 -->
      <span
        class="absolute top-[-127.42px] left-[81px] block h-[678.769px] w-[1680.486px] transition-all duration-500 ease-out"
        :class="isDark ? 'translate-x-0 opacity-100' : '-translate-x-[260px] opacity-0'"
      >
        <span class="absolute inset-[0_-0.36%_0_0] block">
          <img
            src="/images/theme-toggle-moon.svg"
            alt=""
            class="block size-full max-w-none select-none"
            draggable="false"
          />
        </span>
      </span>
    </span>
  </button>
</template>
