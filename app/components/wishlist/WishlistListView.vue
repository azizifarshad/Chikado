<script lang="ts" setup>
import IconBell from '~icons/mdi/bell-outline';
import IconDots from '~icons/mdi/dots-horizontal';
import IconChevronRight from '~icons/mdi/chevron-right';
import IconStar from '~icons/mdi/star';
import IconAccountGroup from '~icons/mdi/account-group-outline';
import IconPencil from '~icons/mdi/pencil-outline';
import CloseFriendsModal from '~/components/wishlist/CloseFriendsModal.vue';
import type { WishlistEntry, WishlistOwner, WishlistVisibility } from '~~/shared/types';

const props = defineProps<{
  owner: WishlistOwner;
  title: string;
  items: WishlistEntry[];
  visibility?: WishlistVisibility;
  /** true = لیست خودم (بدون وضعیت رزرو) */
  isOwner: boolean;
}>();
const emit = defineEmits<{
  (e: 'back'): void;
  (e: 'title-updated', title: string): void;
}>();

const { unreadCount } = useNotifications();
const { updateWishlistTitle } = useWishlist();
const notify = useNotify();

const closeFriendsOpen = ref(false);
const editingTitle = ref(false);
const titleDraft = ref(props.title);
const savingTitle = ref(false);

watch(
  () => props.title,
  (val) => {
    titleDraft.value = val;
  }
);

async function saveTitle() {
  const next = titleDraft.value.trim();
  if (!next || savingTitle.value || !props.visibility) return;
  savingTitle.value = true;
  try {
    const updated = await updateWishlistTitle(props.visibility, next);
    if (updated) {
      emit('title-updated', updated.title);
    }
    editingTitle.value = false;
    notify.success('عنوان ویش‌لیست ذخیره شد');
  } catch {
    notify.error('ویرایش عنوان انجام نشد');
  } finally {
    savingTitle.value = false;
  }
}

const base = computed(() =>
  props.isOwner ? '/profile/wishlist' : `/users/${props.owner.id}/wishlist`
);

const iconBtn =
  'flex h-10 w-10 items-center justify-center rounded-full bg-box-secondary text-primary-500 transition active:scale-90 hover:bg-box-tertiary';
</script>

<template>
  <div
    class="flex min-h-screen flex-col bg-background-secondary"
  >
    <div class="mx-auto w-full max-w-5xl px-4 sm:px-6 lg:px-8 pb-32 pt-6">
      <!-- RTL: اولین فرزند سمت راست است -->
      <div class="flex items-center justify-between">
        <button
          type="button"
          :class="iconBtn"
          aria-label="بازگشت"
          @click="emit('back')"
        >
          <IconChevronRight class="h-5 w-5" />
        </button>
        <div class="flex items-center gap-2">
          <NuxtLink
            v-if="isOwner"
            to="/notifications"
            :class="iconBtn"
            class="relative"
            aria-label="اعلان‌ها"
            title="اعلان‌ها"
          >
            <IconBell class="h-5 w-5" />
            <span
              v-if="unreadCount > 0"
              class="absolute -top-1 -right-1 flex h-4 min-w-4 items-center justify-center rounded-full bg-accent-500 px-1 text-[10px] font-bold text-white shadow"
            >
              {{ unreadCount > 9 ? '+9' : unreadCount }}
            </span>
          </NuxtLink>
          <button type="button" :class="iconBtn" aria-label="بیشتر">
            <IconDots class="h-5 w-5" />
          </button>
        </div>
      </div>

      <header class="mt-6 flex flex-col items-center text-center">
        <img
          :src="owner.avatar"
          alt=""
          class="h-14 w-14 sm:h-16 sm:w-16 rounded-full border-2 border-box-300 bg-box-secondary object-cover shadow-sm"
        />

        <div v-if="isOwner && editingTitle" class="mt-3 flex flex-wrap items-center justify-center gap-2">
          <input
            v-model="titleDraft"
            type="text"
            maxlength="200"
            class="w-48 rounded-xl border border-accent-500 bg-box-primary px-3 py-1.5 text-sm font-bold text-primary-700 outline-none"
          />
          <button
            type="button"
            :disabled="savingTitle || !titleDraft.trim()"
            class="rounded-full bg-accent-500 px-3.5 py-1.5 text-xs font-semibold text-white transition hover:bg-accent-600 disabled:opacity-50"
            @click="saveTitle"
          >
            ذخیره
          </button>
          <button
            type="button"
            class="rounded-full border border-box-300 px-3 py-1.5 text-xs text-primary-500"
            @click="editingTitle = false"
          >
            انصراف
          </button>
        </div>

        <div v-else class="mt-3 flex items-center justify-center gap-2">
          <h1 class="text-lg sm:text-xl font-bold text-primary-700">{{ title }}</h1>
          <button
            v-if="isOwner && visibility"
            type="button"
            class="flex h-7 w-7 items-center justify-center rounded-full text-primary-400 hover:bg-box-secondary hover:text-primary-700"
            aria-label="ویرایش عنوان"
            @click="editingTitle = true"
          >
            <IconPencil class="h-4 w-4" />
          </button>
        </div>

        <div class="mt-1.5 flex flex-wrap items-center justify-center gap-2 text-xs sm:text-sm text-primary-400">
          <span dir="ltr" class="inline-block font-medium">{{ owner.username }}</span>
          <span>· {{ items.length.toLocaleString('fa-IR') }} آیتم</span>
          <span
            v-if="visibility"
            class="inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-[11px] font-medium"
            :class="
              visibility === 'close_friends'
                ? 'bg-emerald-500/15 text-emerald-600 dark:text-emerald-400'
                : 'bg-box-secondary text-primary-400'
            "
          >
            <IconStar v-if="visibility === 'close_friends'" class="h-3 w-3" />
            <IconAccountGroup v-else class="h-3 w-3" />
            {{ visibility === 'close_friends' ? 'کلوز فرند' : 'فالوئرها' }}
          </span>
        </div>

        <button
          v-if="isOwner && visibility === 'close_friends'"
          type="button"
          class="mt-3 inline-flex items-center gap-1.5 rounded-full border border-emerald-500/40 bg-emerald-500/10 px-4 py-1.5 text-xs font-semibold text-emerald-600 dark:text-emerald-400 transition hover:bg-emerald-500/20 active:scale-95"
          @click="closeFriendsOpen = true"
        >
          <IconStar class="h-3.5 w-3.5" />
          مدیریت کلوز فرند
        </button>
      </header>

      <ul
        v-if="items.length"
        class="mt-8 grid grid-cols-2 gap-3 sm:grid-cols-3 sm:gap-4 md:grid-cols-4 lg:grid-cols-4 xl:grid-cols-5"
      >
        <li v-for="item in items" :key="item.id">
          <NuxtLink :to="`${base}/${item.id}`" class="group block">
            <div
              class="relative aspect-[3/4] overflow-hidden rounded-2xl bg-box-secondary shadow-sm transition duration-200 group-hover:scale-[1.02] group-hover:shadow-md"
            >
              <img
                :src="item.image"
                :alt="item.title"
                class="h-full w-full object-cover"
              />
              <!-- فقط برای بازدیدکننده‌ها -->
              <span
                v-if="!isOwner && item.reservedBy?.length"
                class="absolute left-1/2 top-3 -translate-x-1/2 rounded-full bg-black/55 px-3 py-1 text-xs text-white backdrop-blur-md"
              >
                رزرو شده
              </span>
            </div>
            <div class="mt-2.5 flex items-center justify-between gap-2 px-1">
              <p class="truncate text-sm font-semibold text-primary-700 group-hover:text-accent-500">
                {{ item.title }}
              </p>
              <p class="flex-shrink-0 text-xs text-primary-400">
                {{ formatPrice(item.price) }} <span class="text-[10px] text-primary-350">تومان</span>
              </p>
            </div>
          </NuxtLink>
        </li>
      </ul>
      <p v-else class="mt-16 text-center text-sm text-primary-350">
        هنوز کادویی اضافه نشده.
      </p>
    </div>

    <CloseFriendsModal
      v-if="isOwner && visibility === 'close_friends'"
      :open="closeFriendsOpen"
      @close="closeFriendsOpen = false"
    />

    <BottomNav />
  </div>
</template>
