<script lang="ts" setup>
import IconDots from '~icons/mdi/dots-horizontal';
import IconChevronRight from '~icons/mdi/chevron-right';
import IconHeart from '~icons/mdi/heart';
import IconHeartOutline from '~icons/mdi/heart-outline';
import IconArrow from '~icons/mdi/arrow-top-right';
import IconShare from '~icons/mdi/export-variant';
import type { WishlistEntry } from '~~/shared/types';

const props = defineProps<{
  item: WishlistEntry;
  /** true = کادوی خودم (بدون رزرو و علاقه‌مندی) */
  isOwner: boolean;
}>();
const emit = defineEmits<{
  (e: 'back'): void;
  (e: 'toggle-reserve'): void;
  (e: 'toggle-favorite'): void;
}>();

const reservedByOther = computed(
  () => !props.item.reservedByMe && !!props.item.reservedBy?.length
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
        <button v-if="isOwner" type="button" :class="topBtn" aria-label="بیشتر">
          <IconDots class="h-5 w-5" />
        </button>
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

          <button
            v-if="!isOwner"
            type="button"
            class="absolute left-4 top-4 flex h-10 w-10 items-center justify-center rounded-full bg-white/90 text-black shadow transition active:scale-90 hover:bg-white"
            :aria-label="
              item.isFavorite ? 'حذف از علاقه‌مندی‌ها' : 'افزودن به علاقه‌مندی‌ها'
            "
            :aria-pressed="!!item.isFavorite"
            @click="emit('toggle-favorite')"
          >
            <component
              :is="item.isFavorite ? IconHeart : IconHeartOutline"
              class="h-5 w-5 text-red-500"
            />
          </button>

          <div
            v-if="!isOwner && item.reservedBy?.length"
            class="absolute bottom-3 left-3 flex"
          >
            <img
              v-for="(r, i) in item.reservedBy.slice(0, 3)"
              :key="r.id"
              :src="r.avatar"
              alt=""
              class="h-7 w-7 rounded-full border-2 border-white bg-box-secondary object-cover"
              :class="i ? '-mr-2' : ''"
            />
          </div>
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
              </div>

              <!-- رزرو: فقط بازدیدکننده -->
              <button
                v-if="!isOwner"
                type="button"
                class="mt-1 flex-shrink-0 rounded-full px-6 py-2.5 text-sm font-medium transition active:scale-95 disabled:opacity-50"
                :class="
                  item.reservedByMe
                    ? 'border border-[#8b6b45] text-[#8b6b45] hover:bg-[#8b6b45]/10'
                    : 'bg-[#8b6b45] text-white hover:bg-[#785b39]'
                "
                :disabled="reservedByOther"
                @click="emit('toggle-reserve')"
              >
                {{
                  item.reservedByMe
                    ? 'لغو رزرو'
                    : reservedByOther
                      ? 'رزرو شده'
                      : 'رزرو'
                }}
              </button>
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
  </div>
</template>
