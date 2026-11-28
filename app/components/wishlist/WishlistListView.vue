<script lang="ts" setup>
import IconBell from '~icons/mdi/bell-outline';
import IconDots from '~icons/mdi/dots-horizontal';
import IconChevronRight from '~icons/mdi/chevron-right';
import IconStar from '~icons/mdi/star';
import IconAccountGroup from '~icons/mdi/account-group-outline';
import IconPencil from '~icons/mdi/pencil-outline';
import IconTrash from '~icons/mdi/delete-outline';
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
  (e: 'changed'): void;
}>();

const { unreadCount } = useNotifications();
const { updateWishlistTitle, deleteItem, deleteWishlist } = useWishlist();
const notify = useNotify();

const closeFriendsOpen = ref(false);
const editingTitle = ref(false);
const titleDraft = ref(props.title);
const savingTitle = ref(false);
const editingItem = ref<WishlistEntry | null>(null);
const deletingItem = ref<WishlistEntry | null>(null);
const confirmClearList = ref(false);
const actionBusy = ref(false);

async function confirmDeleteItem() {
  const target = deletingItem.value;
  if (!target || actionBusy.value) return;
  actionBusy.value = true;
  try {
    const ok = await deleteItem(target.id);
    if (!ok) {
      notify.error('حذف کادو انجام نشد');
      return;
    }
    deletingItem.value = null;
    await refreshNuxtData();
    emit('changed');
    notify.success('کادو حذف شد');
  } finally {
    actionBusy.value = false;
  }
}

async function confirmDeleteList() {
  if (!props.visibility || actionBusy.value) return;
  actionBusy.value = true;
  try {
    const ok = await deleteWishlist(props.visibility);
    if (!ok) {
      notify.error('حذف لیست انجام نشد');
      return;
    }
    confirmClearList.value = false;
    await refreshNuxtData();
    emit('changed');
    notify.success('لیست پاک شد');
  } finally {
    actionBusy.value = false;
  }
}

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
            {{ visibility === 'close_friends' ? 'کلوز فرند' : 'دنبال‌کننده‌ها' }}
          </span>
        </div>

        <div v-if="isOwner && visibility" class="mt-3 flex flex-wrap items-center justify-center gap-2">
          <button
            v-if="visibility === 'close_friends'"
            type="button"
            class="inline-flex items-center gap-1.5 rounded-full border border-emerald-500/40 bg-emerald-500/10 px-4 py-1.5 text-xs font-semibold text-emerald-600 dark:text-emerald-400 transition hover:bg-emerald-500/20 active:scale-95"
            @click="closeFriendsOpen = true"
          >
            <IconStar class="h-3.5 w-3.5" />
            مدیریت کلوز فرند
          </button>

          <button
            type="button"
            class="inline-flex items-center gap-1 rounded-full border border-red-300/70 bg-red-500/5 px-3.5 py-1.5 text-xs font-medium text-red-500 transition hover:bg-red-500/15 active:scale-95"
            @click="confirmClearList = true"
          >
            <IconTrash class="h-3.5 w-3.5" />
            حذف لیست
          </button>
        </div>
      </header>

      <ul
        v-if="items.length"
        class="mt-8 grid grid-cols-2 gap-3 sm:grid-cols-3 sm:gap-4 md:grid-cols-4 lg:grid-cols-4 xl:grid-cols-5"
      >
        <li v-for="item in items" :key="item.id" class="relative">
          <NuxtLink :to="`${base}/${item.id}`" class="group block">
            <div
              class="relative aspect-[3/4] overflow-hidden rounded-2xl bg-box-secondary shadow-sm transition duration-200 group-hover:scale-[1.02] group-hover:shadow-md"
            >
              <img
                :src="item.image"
                :alt="item.title"
                class="h-full w-full object-cover"
              />
              <!-- وضعیت رزرو بدون نمایش هویت رزروکننده -->
              <span
                v-if="item.isReserved || item.reservedBy?.length"
                class="absolute right-2 top-2 rounded-full bg-black/60 px-2.5 py-1 text-[11px] font-medium text-white backdrop-blur-md shadow-sm"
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

          <div v-if="isOwner" class="absolute left-2 top-2 z-10 flex items-center gap-1.5">
            <button
              type="button"
              class="flex h-8 w-8 items-center justify-center rounded-full bg-white/90 text-primary-700 shadow-sm backdrop-blur transition hover:bg-white active:scale-90"
              aria-label="ویرایش کادو"
              title="ویرایش کادو"
              @click.prevent.stop="editingItem = item"
            >
              <IconPencil class="h-4 w-4" />
            </button>
            <button
              type="button"
              class="flex h-8 w-8 items-center justify-center rounded-full bg-white/90 text-red-600 shadow-sm backdrop-blur transition hover:bg-white active:scale-90"
              aria-label="حذف کادو"
              title="حذف کادو"
              @click.prevent.stop="deletingItem = item"
            >
              <IconTrash class="h-4 w-4" />
            </button>
          </div>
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

    <AddWishlistItemModal
      v-if="isOwner && editingItem"
      :edit-item="{ item: editingItem, visibility }"
      @close="editingItem = null"
      @saved="emit('changed')"
    />

    <!-- Confirm delete item or clear list -->
    <div
      v-if="isOwner && (deletingItem || confirmClearList)"
      class="fixed inset-0 z-[110] flex items-center justify-center bg-black/45 p-4 backdrop-blur-sm"
      @click.self="deletingItem = null; confirmClearList = false"
    >
      <div
        dir="rtl"
        role="alertdialog"
        aria-modal="true"
        class="w-full max-w-sm rounded-3xl border border-box-300 bg-box-primary p-6 shadow-2xl"
      >
        <h3 class="text-base font-bold text-primary-700">
          {{ deletingItem ? 'حذف کادو' : 'حذف ویش‌لیست' }}
        </h3>
        <p class="mt-2 text-xs leading-6 text-primary-400">
          {{
            deletingItem
              ? `آیا از حذف «${deletingItem.title}» مطمئن هستید؟`
              : `تمام کادوهای لیست «${title}» حذف می‌شوند. مطمئن هستید؟`
          }}
        </p>
        <div class="mt-5 flex gap-2.5">
          <button
            type="button"
            :disabled="actionBusy"
            class="flex-1 rounded-full bg-red-600 py-2.5 text-xs font-semibold text-white transition hover:bg-red-700 active:scale-95 disabled:opacity-50"
            @click="deletingItem ? confirmDeleteItem() : confirmDeleteList()"
          >
            بله، حذف شود
          </button>
          <button
            type="button"
            class="flex-1 rounded-full border border-box-300 bg-box-secondary py-2.5 text-xs font-medium text-primary-600 transition active:scale-95"
            @click="deletingItem = null; confirmClearList = false"
          >
            انصراف
          </button>
        </div>
      </div>
    </div>

    <BottomNav />
  </div>
</template>
