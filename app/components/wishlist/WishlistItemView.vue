<script lang="ts" setup>
import IconChevronRight from '~icons/mdi/chevron-right';
import IconArrow from '~icons/mdi/arrow-top-right';
import IconShare from '~icons/mdi/export-variant';
import IconPencil from '~icons/mdi/pencil-outline';
import IconTrash from '~icons/mdi/delete-outline';
import IconSwapHorizontal from '~icons/mdi/swap-horizontal';
import IconStar from '~icons/mdi/star';
import IconAccountGroup from '~icons/mdi/account-group-outline';
import IconCalendar from '~icons/mdi/calendar-month-outline';
import { addYearsIso, formatIsoToJFull, isoToJ, jToIso, tehranTodayIso, tehranTodayJ, type JDate } from '~/utils/jalali';
import type { WishlistEntry, WishlistVisibility } from '~~/shared/types';

const props = defineProps<{
  item: WishlistEntry;
  /** true = کادوی خودم (بدون رزرو) */
  isOwner: boolean;
  isGuest?: boolean;
  visibility?: WishlistVisibility;
  wishlistTitle?: string;
  busy?: boolean;
}>();
const emit = defineEmits<{
  (e: 'back'): void;
  (e: 'reserve', targetDate: string): void;
  (e: 'cancel-reserve'): void;
  (e: 'require-auth'): void;
  (e: 'edit'): void;
  (e: 'delete'): void;
  (e: 'move', target: WishlistVisibility): void;
}>();

const datePickerOpen = ref(false);

function onReserveButtonClick() {
  if (props.isGuest) {
    emit('require-auth');
    return;
  }
  datePickerOpen.value = true;
}
const minTargetDate = computed<JDate>(() => tehranTodayJ());
const maxTargetDate = computed<JDate>(
  () => isoToJ(addYearsIso(tehranTodayIso(), 1)) ?? tehranTodayJ()
);
const selectedTargetDate = computed<JDate | null>(
  () => isoToJ(props.item.reservationDate) ?? minTargetDate.value
);
const formattedReservationDate = computed(() =>
  formatIsoToJFull(props.item.reservationDate)
);

function onPickReserveDate(day: JDate) {
  datePickerOpen.value = false;
  emit('reserve', jToIso(day));
}

const confirmDelete = ref(false);
const otherVisibility = computed<WishlistVisibility>(() =>
  props.visibility === 'close_friends' ? 'followers' : 'close_friends'
);

const reservedByOther = computed(
  () =>
    !props.item.reservedByMe
    && (!!props.item.isReserved || !!props.item.reservedBy?.length)
);

async function share() {
  const url = window.location.href;
  try {
    if (navigator.share)
      await navigator.share({ title: props.item.title, url });
    else await navigator.clipboard.writeText(url);
  } catch {
    /* کاربر لغو کرد */
  }
}

const topBtn =
  'flex h-10 w-10 items-center justify-center rounded-full bg-box-secondary text-primary-500 transition active:scale-90 hover:bg-box-tertiary';
</script>

<template>
  <div class="flex min-h-screen flex-col bg-background-secondary">
    <div class="mx-auto w-full max-w-4xl lg:max-w-5xl px-4 sm:px-6 lg:px-8 py-4 md:py-8">
      <!-- نوار بالا (RTL: اولین فرزند راست) -->
      <div
        class="flex h-14 items-center justify-between pb-3"
      >
        <button
          type="button"
          :class="topBtn"
          aria-label="بازگشت"
          @click="emit('back')"
        >
          <IconChevronRight class="h-5 w-5" />
        </button>
        <div v-if="isOwner" class="flex items-center gap-2">
          <button
            type="button"
            :disabled="busy"
            :class="topBtn"
            aria-label="ویرایش کادو"
            title="ویرایش کادو"
            @click="emit('edit')"
          >
            <IconPencil class="h-5 w-5" />
          </button>
          <button
            type="button"
            :disabled="busy"
            class="flex h-10 w-10 items-center justify-center rounded-full bg-red-500/10 text-red-500 transition active:scale-90 hover:bg-red-500/20 disabled:opacity-50"
            aria-label="حذف کادو"
            title="حذف کادو"
            @click="confirmDelete = true"
          >
            <IconTrash class="h-5 w-5" />
          </button>
        </div>
      </div>

      <!-- محتوای کادو: موبایل ستونی / دسکتاپ دو ستونه -->
      <div class="mt-2 md:grid md:grid-cols-2 md:gap-8 lg:gap-12 md:items-start md:rounded-3xl md:bg-box-primary md:p-8 md:border md:border-box-300 md:shadow-sm">
        <!-- تصویر -->
        <div class="relative aspect-[4/5] w-full overflow-hidden rounded-3xl bg-box-secondary shadow-sm">
          <img
            :src="item.image"
            :alt="item.title"
            class="h-full w-full object-cover"
          />

          <span
            v-if="!isOwner && (item.isReserved || item.reservedBy?.length)"
            class="absolute right-4 top-4 rounded-full bg-black/60 px-3 py-1 text-xs font-medium text-white backdrop-blur-md shadow-sm"
          >
            {{ item.reservedByMe ? 'رزرو شده توسط شما' : 'رزرو شده' }}
          </span>
        </div>

        <!-- اطلاعات -->
        <div class="flex flex-col justify-between pt-5 md:pt-0 md:min-h-[420px]">
          <div>
            <div class="flex items-start justify-between gap-3">
              <div>
                <h1 class="text-xl sm:text-2xl font-bold text-primary-700">{{ item.title }}</h1>
                <p class="mt-2 text-base sm:text-lg font-semibold text-accent-500">
                  {{ formatPrice(item.price) }} <span class="text-xs text-primary-400">تومان</span>
                </p>
                <p
                  v-if="item.brand"
                  class="mt-1 text-sm text-primary-400"
                  dir="ltr"
                  style="text-align: right"
                >
                  {{ item.brand }}
                </p>

                <!-- Owner wishlist badge + quick move -->
                <div v-if="isOwner && visibility" class="mt-3 flex flex-wrap items-center gap-2">
                  <span
                    class="inline-flex items-center gap-1 rounded-full px-2.5 py-1 text-xs font-medium"
                    :class="
                      visibility === 'close_friends'
                        ? 'bg-emerald-500/15 text-emerald-600 dark:text-emerald-400'
                        : 'bg-box-secondary text-primary-500'
                    "
                  >
                    <IconStar v-if="visibility === 'close_friends'" class="h-3.5 w-3.5" />
                    <IconAccountGroup v-else class="h-3.5 w-3.5" />
                    {{
                      wishlistTitle ||
                      (visibility === 'close_friends'
                        ? 'لیست کادو دوستای خاص'
                        : isOwner
                          ? 'لیست کادو من'
                          : 'لیست کادو')
                    }}
                  </span>

                  <button
                    type="button"
                    :disabled="busy"
                    class="inline-flex items-center gap-1 rounded-full border border-box-300 bg-box-secondary px-3 py-1 text-xs font-medium text-primary-600 transition hover:bg-box-tertiary active:scale-95 disabled:opacity-50"
                    @click="emit('move', otherVisibility)"
                  >
                    <IconSwapHorizontal class="h-3.5 w-3.5" />
                    {{
                      otherVisibility === 'followers'
                        ? 'انتقال به لیست اصلی (دنبال‌کننده‌ها)'
                        : 'انتقال به دوستای خاص'
                    }}
                  </button>
                </div>
              </div>

              <!-- رزرو: فقط بازدیدکننده (صاحب لیست وضعیت رزرو را نمی‌بیند) -->
              <div v-if="!isOwner" class="mt-1 flex flex-shrink-0 flex-col items-end gap-2">
                <div v-if="item.reservedByMe" class="flex flex-wrap items-center justify-end gap-2">
                  <button
                    type="button"
                    :disabled="busy"
                    class="rounded-full border border-box-300 bg-box-secondary px-4 py-2 text-xs font-medium text-primary-600 transition hover:bg-box-tertiary active:scale-95 disabled:opacity-50"
                    @click="datePickerOpen = true"
                  >
                    ویرایش تاریخ
                  </button>
                  <button
                    type="button"
                    :disabled="busy"
                    class="rounded-full border border-[#8b6b45] px-5 py-2 text-sm font-medium text-[#8b6b45] transition hover:bg-[#8b6b45]/10 active:scale-95 disabled:opacity-50"
                    @click="emit('cancel-reserve')"
                  >
                    لغو رزرو
                  </button>
                </div>

                <button
                  v-else
                  type="button"
                  class="rounded-full px-6 py-2.5 text-sm font-medium transition active:scale-95 disabled:opacity-50 bg-[#8b6b45] text-white hover:bg-[#785b39]"
                  :disabled="reservedByOther || busy"
                  @click="onReserveButtonClick"
                >
                  {{ reservedByOther ? 'رزرو شده' : 'رزرو' }}
                </button>

                <span v-if="isGuest" class="text-[11px] text-primary-400">
                  برای رزرو، ابتدا وارد شوید
                </span>

                <span
                  v-if="item.reservedByMe && formattedReservationDate"
                  class="inline-flex items-center gap-1 rounded-full bg-box-secondary px-3 py-1 text-[11px] font-medium text-primary-500"
                >
                  <IconCalendar class="h-3.5 w-3.5 text-[#8b6b45]" />
                  تاریخ اهدای کادو: {{ formattedReservationDate }}
                </span>
              </div>
            </div>

            <!-- سایز و رنگ (فقط نمایشی) -->
            <div
              v-if="item.size || item.colors?.length"
              class="mt-6 flex flex-wrap items-center gap-3 border-t border-box-300/60 pt-4"
            >
              <template v-if="item.size">
                <span class="text-sm font-medium text-primary-700">سایز:</span>
                <span
                  class="flex h-8 w-8 items-center justify-center rounded-full bg-black text-[11px] text-white ring-2 ring-white outline outline-1 outline-black"
                >
                  {{ item.size }}
                </span>
              </template>
              <template v-if="item.colors?.length">
                <span class="mr-3 text-sm font-medium text-primary-700">رنگ:</span>
                <span
                  v-for="c in item.colors"
                  :key="c"
                  class="h-7 w-7 rounded-full border border-box-300"
                  :class="
                    c === item.color
                      ? 'ring-2 ring-accent-500 ring-offset-2'
                      : ''
                  "
                  :style="{ backgroundColor: c }"
                />
              </template>
            </div>
          </div>

          <!-- RTL: share راست، فروشگاه چپ‌تر -->
          <div class="mt-8 flex items-center justify-start gap-4 border-t border-box-300/60 pt-6">
            <button
              type="button"
              class="flex h-12 w-12 sm:h-14 sm:w-14 items-center justify-center rounded-full bg-box-primary text-primary-500 border border-box-300 shadow-sm transition active:scale-90 hover:bg-box-secondary"
              aria-label="اشتراک‌گذاری"
              @click="share"
            >
              <IconShare class="h-5 w-5" />
            </button>
            <component
              :is="item.shopUrl ? 'a' : 'span'"
              :href="item.shopUrl"
              target="_blank"
              rel="noopener noreferrer"
              class="flex h-12 sm:h-14 flex-1 max-w-xs items-center justify-center gap-2 rounded-full bg-black text-sm font-medium text-white transition active:scale-95 hover:bg-neutral-800 shadow-sm"
              :class="item.shopUrl ? '' : 'pointer-events-none opacity-40'"
            >
              <IconArrow class="h-5 w-5" />
              مشاهده در فروشگاه
            </component>
          </div>
        </div>
      </div>
    </div>

    <JalaliDatePicker
      v-if="!isOwner"
      v-model:open="datePickerOpen"
      :selected="selectedTargetDate"
      :min-date="minTargetDate"
      :max-date="maxTargetDate"
      :show-today="true"
      subtitle="تاریخ اهدای کادو را انتخاب کنید. بعد از این تاریخ رزرو شما حذف می‌شود."
      @select="onPickReserveDate"
    />

    <!-- Delete confirmation -->
    <div
      v-if="isOwner && confirmDelete"
      class="fixed inset-0 z-[110] flex items-center justify-center bg-black/45 p-4 backdrop-blur-sm"
      @click.self="confirmDelete = false"
    >
      <div
        dir="rtl"
        role="alertdialog"
        aria-modal="true"
        class="w-full max-w-sm rounded-3xl border border-box-300 bg-box-primary p-6 shadow-2xl"
      >
        <h3 class="text-base font-bold text-primary-700">حذف کادو</h3>
        <p class="mt-2 text-xs leading-6 text-primary-400">
          آیا از حذف «{{ item.title }}» مطمئن هستید؟ این عمل قابل بازگشت نیست.
        </p>
        <div class="mt-5 flex gap-2.5">
          <button
            type="button"
            :disabled="busy"
            class="flex-1 rounded-full bg-red-600 py-2.5 text-xs font-semibold text-white transition hover:bg-red-700 active:scale-95 disabled:opacity-50"
            @click="confirmDelete = false; emit('delete')"
          >
            بله، حذف شود
          </button>
          <button
            type="button"
            class="flex-1 rounded-full border border-box-300 bg-box-secondary py-2.5 text-xs font-medium text-primary-600 transition active:scale-95"
            @click="confirmDelete = false"
          >
            انصراف
          </button>
        </div>
      </div>
    </div>
  </div>
</template>
