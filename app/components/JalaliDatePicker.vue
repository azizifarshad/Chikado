<script lang="ts" setup>
import { computed, ref, watch } from 'vue'
import IconChevronRight from '~icons/mdi/chevron-right'
import IconChevronLeft from '~icons/mdi/chevron-left'
import IconChevronDown from '~icons/mdi/chevron-down'

import {
  JALALI_MONTHS,
  WEEKDAYS_SHORT,
  compareJDate,
  dateToJ,
  firstWeekdayOffset,
  monthLength,
  sameDay,
  tehranTodayJ,
  toFa,
  type JDate,
} from '~/utils/jalali'

/**
 * Bottom-sheet / modal datepicker for the Jalali calendar.
 *
 * Three levels, so you can jump far in a few taps:
 *   day grid  →  (tap the title)  →  month grid  →  (tap the year)  →  year grid
 * Picking a year goes back to the months, picking a month goes back to the days,
 * and tapping a day emits `select` right away.
 */

const MIN_YEAR = 1300
const MAX_YEAR = 1500
const YEARS_PER_PAGE = 12

type View = 'day' | 'month' | 'year'

const props = withDefaults(
  defineProps<{
    open: boolean
    /** The currently selected date (highlighted in the grid). */
    selected?: JDate | null
    /** Month to show when the picker opens. Defaults to the month of `selected`. */
    focus?: { jy: number; jm: number }
    /** Return true for days that should get an event dot. */
    hasEvent?: (day: JDate) => boolean
    /** Show the "today" quick-select button in the footer. */
    showToday?: boolean
    /** Optional inclusive minimum selectable date. */
    minDate?: JDate | null
    /** Optional inclusive maximum selectable date. */
    maxDate?: JDate | null
    /** Optional caption/hint rendered above the calendar header. */
    subtitle?: string
  }>(),
  {
    selected: null,
    focus: undefined,
    hasEvent: undefined,
    showToday: true,
    minDate: null,
    maxDate: null,
    subtitle: undefined,
  },
)

const emit = defineEmits<{
  'update:open': [value: boolean]
  select: [day: JDate]
}>()

const today = tehranTodayJ()

const view = ref<View>('day')
const viewYear = ref(props.selected?.jy ?? props.focus?.jy ?? today.jy)
const viewMonth = ref(props.selected?.jm ?? props.focus?.jm ?? today.jm)
const yearPageStart = ref(MIN_YEAR)

const clampYear = (y: number) => Math.min(MAX_YEAR, Math.max(MIN_YEAR, y))

function isDateDisabled(day: JDate): boolean {
  if (props.minDate && compareJDate(day, props.minDate) < 0) return true
  if (props.maxDate && compareJDate(day, props.maxDate) > 0) return true
  return false
}

function isMonthDisabled(jy: number, jm: number): boolean {
  const first = { jy, jm, jd: 1 }
  const last = { jy, jm, jd: monthLength(jy, jm) }
  if (props.minDate && compareJDate(last, props.minDate) < 0) return true
  if (props.maxDate && compareJDate(first, props.maxDate) > 0) return true
  return false
}

function isYearDisabled(jy: number): boolean {
  if (props.minDate && jy < props.minDate.jy) return true
  if (props.maxDate && jy > props.maxDate.jy) return true
  return false
}

function clampToAllowedMonth(jy: number, jm: number): { jy: number; jm: number } {
  let y = clampYear(jy)
  let m = jm
  if (props.minDate && (y < props.minDate.jy || (y === props.minDate.jy && m < props.minDate.jm))) {
    y = props.minDate.jy
    m = props.minDate.jm
  }
  if (props.maxDate && (y > props.maxDate.jy || (y === props.maxDate.jy && m > props.maxDate.jm))) {
    y = props.maxDate.jy
    m = props.maxDate.jm
  }
  return { jy: y, jm: m }
}

// Every time the sheet opens, start from the requested month at the day level.
watch(
  () => props.open,
  (open) => {
    if (!open) return
    const base = props.selected ?? props.focus ?? today
    const clamped = clampToAllowedMonth(base.jy, base.jm)
    viewYear.value = clamped.jy
    viewMonth.value = clamped.jm
    view.value = 'day'
  },
)

/* -------------------------------------------------------------------------- */
/* Navigation                                                                 */
/* -------------------------------------------------------------------------- */

/** Where a prev/next step would land, or null when it would leave the allowed range. */
function stepped(delta: 1 | -1): { y: number; m: number; page: number } | null {
  let y = viewYear.value
  let m = viewMonth.value
  let page = yearPageStart.value

  if (view.value === 'day') {
    m += delta
    if (m > 12) {
      m = 1
      y++
    } else if (m < 1) {
      m = 12
      y--
    }
    if (y < MIN_YEAR || y > MAX_YEAR || isMonthDisabled(y, m)) return null
  } else if (view.value === 'month') {
    y += delta
    if (y < MIN_YEAR || y > MAX_YEAR || isYearDisabled(y)) return null
  } else {
    page += delta * YEARS_PER_PAGE
    if (page + YEARS_PER_PAGE - 1 < MIN_YEAR || page > MAX_YEAR) return null
    if (props.minDate && page + YEARS_PER_PAGE - 1 < props.minDate.jy) return null
    if (props.maxDate && page > props.maxDate.jy) return null
  }
  return { y, m, page }
}

const canPrev = computed(() => stepped(-1) !== null)
const canNext = computed(() => stepped(1) !== null)

function step(delta: 1 | -1) {
  const next = stepped(delta)
  if (!next) return
  viewYear.value = next.y
  viewMonth.value = next.m
  yearPageStart.value = next.page
}

function openMonthView() {
  view.value = 'month'
}

function openYearView() {
  // Pages are aligned to MIN_YEAR so they never overlap.
  yearPageStart.value = viewYear.value - ((viewYear.value - MIN_YEAR) % YEARS_PER_PAGE)
  view.value = 'year'
}

function pickYear(y: number) {
  if (isYearDisabled(y)) return
  viewYear.value = y
  view.value = 'month'
}

function pickMonth(m: number) {
  if (isMonthDisabled(viewYear.value, m)) return
  viewMonth.value = m
  view.value = 'day'
}

function pickDay(jd: number) {
  const day = { jy: viewYear.value, jm: viewMonth.value, jd }
  if (isDateDisabled(day)) return
  emit('select', day)
}

const canPickToday = computed(() => !isDateDisabled(today))

function pickToday() {
  if (!canPickToday.value) return
  emit('select', { ...today })
}

function close() {
  emit('update:open', false)
}

/* -------------------------------------------------------------------------- */
/* Derived                                                                    */
/* -------------------------------------------------------------------------- */

// The grid is Saturday-first; WEEKDAYS_SHORT is indexed by JS getDay() (Sunday = 0).
const weekdayLabels = [6, 0, 1, 2, 3, 4, 5].map((i) => WEEKDAYS_SHORT[i] as string)

const blanks = computed(() => firstWeekdayOffset(viewYear.value, viewMonth.value))

const days = computed(() =>
  Array.from({ length: monthLength(viewYear.value, viewMonth.value) }, (_, i) => i + 1),
)

const markedDays = computed(() => {
  const set = new Set<number>()
  if (!props.hasEvent) return set
  for (const jd of days.value) {
    if (props.hasEvent({ jy: viewYear.value, jm: viewMonth.value, jd })) set.add(jd)
  }
  return set
})

const yearList = computed(() =>
  Array.from({ length: YEARS_PER_PAGE }, (_, i) => yearPageStart.value + i).filter(
    (y) => y >= MIN_YEAR && y <= MAX_YEAR,
  ),
)

const title = computed(() => {
  if (view.value === 'day') return `${JALALI_MONTHS[viewMonth.value - 1]} ${toFa(viewYear.value)}`
  if (view.value === 'month') return toFa(viewYear.value)
  const list = yearList.value
  return `${toFa(list[0] ?? yearPageStart.value)} – ${toFa(list[list.length - 1] ?? yearPageStart.value)}`
})

function dayClass(jd: number) {
  const day = { jy: viewYear.value, jm: viewMonth.value, jd }
  if (isDateDisabled(day)) {
    return 'cursor-not-allowed border border-transparent text-primary-300/40 opacity-40'
  }
  const isSel = props.selected ? sameDay(day, props.selected) : false
  const isTod = sameDay(day, today)
  const hasEv = markedDays.value.has(jd)

  if (isSel) return 'bg-accent-500 font-bold text-white shadow-sm ring-2 ring-accent-300'
  if (hasEv) return 'bg-accent-100/80 dark:bg-accent-950/60 border border-accent-400 font-bold text-accent-600 dark:text-accent-400 shadow-2xs'
  if (isTod) return 'bg-box-secondary font-bold text-primary-700 ring-1 ring-primary-500'
  return 'border border-box-300/60 bg-box-secondary/20 text-primary-700 hover:bg-box-secondary'
}

function monthClass(m: number) {
  if (isMonthDisabled(viewYear.value, m)) {
    return 'cursor-not-allowed border border-transparent text-primary-300/40 opacity-40'
  }
  if (props.selected && props.selected.jy === viewYear.value && props.selected.jm === m) {
    return 'bg-accent-500 font-bold text-white shadow-sm'
  }
  if (today.jy === viewYear.value && today.jm === m) {
    return 'bg-box-secondary font-semibold text-primary-700 ring-1 ring-primary-400'
  }
  return 'border border-box-300/60 bg-box-secondary/30 text-primary-500 hover:bg-box-secondary'
}

function yearClass(y: number) {
  if (isYearDisabled(y)) {
    return 'cursor-not-allowed border border-transparent text-primary-300/40 opacity-40'
  }
  if (props.selected && props.selected.jy === y) return 'bg-accent-500 font-bold text-white shadow-sm'
  if (today.jy === y) return 'bg-box-secondary font-semibold text-primary-700 ring-1 ring-primary-400'
  return 'border border-box-300/60 bg-box-secondary/30 text-primary-500 hover:bg-box-secondary'
}
</script>

<template>
  <div dir="rtl">
    <Transition
      enter-active-class="transition-opacity duration-200"
      leave-active-class="transition-opacity duration-150"
      enter-from-class="opacity-0"
      leave-to-class="opacity-0"
    >
      <div v-if="open" class="fixed inset-0 z-[80] bg-black/40 backdrop-blur-sm" @click="close"></div>
    </Transition>

    <Transition
      enter-active-class="transition duration-300 ease-out"
      leave-active-class="transition duration-200 ease-in"
      enter-from-class="translate-y-full sm:translate-y-4 sm:opacity-0"
      leave-to-class="translate-y-full sm:translate-y-4 sm:opacity-0"
    >
      <div
        v-if="open"
        class="fixed inset-x-0 bottom-0 z-[90] sm:inset-auto sm:left-1/2 sm:top-1/2 sm:-translate-x-1/2 sm:-translate-y-1/2 sm:w-full sm:max-w-md rounded-t-[2rem] sm:rounded-3xl border border-box-300 bg-box-primary px-5 pb-8 pt-5 shadow-2xl"
        role="dialog"
        aria-modal="true"
        aria-label="انتخاب تاریخ"
      >
        <div class="mx-auto h-1 w-10 rounded-full bg-box-300 sm:hidden"></div>

        <p
          v-if="subtitle"
          class="mt-3 rounded-2xl border border-box-300/60 bg-box-secondary/50 px-3.5 py-2.5 text-center text-xs leading-5 text-primary-500"
        >
          {{ subtitle }}
        </p>

        <!-- Header: prev / title / next -->
        <div class="mt-4 flex items-center justify-between">
          <button
            type="button"
            class="flex h-9 w-9 items-center justify-center rounded-full bg-box-secondary text-primary-700 transition active:scale-90 disabled:opacity-30 hover:bg-box-tertiary"
            :disabled="!canPrev"
            aria-label="قبلی"
            @click="step(-1)"
          >
            <IconChevronRight class="h-5 w-5" />
          </button>

          <button
            v-if="view !== 'year'"
            type="button"
            class="flex items-center gap-1 rounded-full px-3 py-1.5 text-sm font-bold text-primary-700 transition hover:bg-box-secondary active:scale-95"
            :aria-label="view === 'day' ? 'انتخاب ماه و سال' : 'انتخاب سال'"
            @click="view === 'day' ? openMonthView() : openYearView()"
          >
            {{ title }}
            <IconChevronDown class="h-4 w-4 text-primary-350" />
          </button>
          <p v-else class="px-3 py-1.5 text-sm font-bold text-primary-700">{{ title }}</p>

          <button
            type="button"
            class="flex h-9 w-9 items-center justify-center rounded-full bg-box-secondary text-primary-700 transition active:scale-90 disabled:opacity-30 hover:bg-box-tertiary"
            :disabled="!canNext"
            aria-label="بعدی"
            @click="step(1)"
          >
            <IconChevronLeft class="h-5 w-5" />
          </button>
        </div>

        <!-- Body (fixed min-height so the sheet doesn't jump between 5- and 6-row months) -->
        <div class="mt-3 min-h-[19.5rem]">
          <!-- Days -->
          <template v-if="view === 'day'">
            <div class="grid grid-cols-7 text-center border-b border-box-300/60 pb-1.5">
              <span
                v-for="(label, idx) in weekdayLabels"
                :key="label"
                class="py-1 text-xs font-semibold"
                :class="idx === 6 ? 'text-red-500 font-bold' : 'text-primary-400'"
              >
                {{ label }}
              </span>
            </div>

            <div class="grid grid-cols-7 gap-1 pt-2">
              <span v-for="n in blanks" :key="`b${n}`"></span>

              <button
                v-for="jd in days"
                :key="jd"
                type="button"
                :disabled="isDateDisabled({ jy: viewYear, jm: viewMonth, jd })"
                class="flex flex-col items-center justify-center h-10 w-full rounded-xl transition-all"
                :class="dayClass(jd)"
                @click="pickDay(jd)"
              >
                <span class="text-xs sm:text-sm font-medium leading-none">
                  {{ toFa(jd) }}
                </span>
                <span
                  v-if="markedDays.has(jd)"
                  class="mt-0.5 h-1 w-1 rounded-full bg-accent-500"
                ></span>
              </button>
            </div>
          </template>

          <!-- Months -->
          <div v-else-if="view === 'month'" class="grid grid-cols-3 gap-2.5 pt-2">
            <button
              v-for="(name, i) in JALALI_MONTHS"
              :key="name"
              type="button"
              :disabled="isMonthDisabled(viewYear, i + 1)"
              class="rounded-2xl py-3.5 text-sm font-medium transition active:scale-95 disabled:active:scale-100"
              :class="monthClass(i + 1)"
              @click="pickMonth(i + 1)"
            >
              {{ name }}
            </button>
          </div>

          <!-- Years -->
          <div v-else class="grid grid-cols-3 gap-2.5 pt-2">
            <button
              v-for="y in yearList"
              :key="y"
              type="button"
              :disabled="isYearDisabled(y)"
              class="rounded-2xl py-3.5 text-sm font-medium transition active:scale-95 disabled:active:scale-100"
              :class="yearClass(y)"
              @click="pickYear(y)"
            >
              {{ toFa(y) }}
            </button>
          </div>
        </div>

        <!-- Footer -->
        <div class="mt-4 flex gap-3">
          <button
            v-if="showToday"
            type="button"
            :disabled="!canPickToday"
            class="flex-1 rounded-full bg-accent-500 py-2.5 text-sm font-semibold text-white transition active:scale-95 hover:bg-accent-600 shadow-sm disabled:opacity-40"
            @click="pickToday"
          >
            امروز
          </button>

          <button
            type="button"
            class="flex-1 rounded-full border border-box-300 bg-box-primary py-2.5 text-sm font-medium text-primary-500 transition hover:bg-box-secondary active:scale-95"
            @click="close"
          >
            بستن
          </button>
        </div>
      </div>
    </Transition>
  </div>
</template>
