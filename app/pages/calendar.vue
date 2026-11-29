<script lang="ts" setup>
import { computed, ref, watch } from 'vue'
import FullCalendar from '@fullcalendar/vue3'
import dayGridPlugin from '@fullcalendar/daygrid'
import interactionPlugin from '@fullcalendar/interaction'
import type { CalendarOptions } from '@fullcalendar/core'
import IconChevronRight from '~icons/mdi/chevron-right'
import IconChevronLeft from '~icons/mdi/chevron-left'
import IconToday from '~icons/mdi/calendar-today'
import IconPlus from '~icons/mdi/plus'
import IconPencil from '~icons/mdi/pencil-outline'
import IconTrash from '~icons/mdi/delete-outline'
import IconCalendar from '~icons/mdi/calendar-month-outline'
import IconChevronDown from '~icons/mdi/chevron-down'

import {
  JALALI_MONTHS,
  WEEKDAYS_SHORT,
  dateToJ,
  eventsOn,
  formatJ,
  formatJFull,
  jToDate,
  jalaliMonthRange,
  monthLength,
  nextOccurrence,
  sameDay,
  toFa,
  type CalendarEvent,
  type JDate,
} from '~/utils/jalali'
import type { CalendarEventCategory } from '~~/shared/types'

/* -------------------------------------------------------------------------- */
/* Data                                                                       */
/* -------------------------------------------------------------------------- */

const headers = import.meta.server ? useRequestHeaders(['cookie']) : undefined
const { data: eventsData, refresh: refreshEvents } = await useFetch<CalendarEvent[]>('/api/v1/calendar/events', {
  credentials: 'include',
  headers,
})
const events = ref<CalendarEvent[]>(eventsData.value ? [...eventsData.value] : [])

watch(eventsData, (val) => {
  if (val) {
    events.value = [...val]
  }
})

/* -------------------------------------------------------------------------- */
/* State                                                                      */
/* -------------------------------------------------------------------------- */

const today = dateToJ(new Date())

const current = ref({ jy: today.jy, jm: today.jm })
const selected = ref<JDate>({ ...today })

type CalendarFilter = 'all' | CalendarEventCategory

const activeFilter = ref<CalendarFilter>('all')

const filterTabs: { key: CalendarFilter; label: string }[] = [
  { key: 'all', label: 'همه' },
  { key: 'occasion', label: 'مناسبت‌ها' },
  { key: 'birthday', label: 'تولد دوستان' },
  { key: 'personal', label: 'شخصی' },
]

function categoryOf(e: CalendarEvent): CalendarEventCategory {
  if (e.category) return e.category
  if (e.id.startsWith('birthday_')) return 'birthday'
  return e.source === 'user' ? 'personal' : 'occasion'
}

const filteredEvents = computed(() =>
  activeFilter.value === 'all'
    ? events.value
    : events.value.filter((e) => categoryOf(e) === activeFilter.value),
)

const calendarRef = ref<InstanceType<typeof FullCalendar> | null>(null)

/* -------------------------------------------------------------------------- */
/* Derived                                                                    */
/* -------------------------------------------------------------------------- */

const monthTitle = computed(() => JALALI_MONTHS[current.value.jm - 1])
const yearTitle = computed(() => toFa(current.value.jy))

/** Days (1..31) of the visible month that have at least one event. */
const daysWithEvents = computed(() => {
  const set = new Set<number>()
  const { jy, jm } = current.value
  for (let jd = 1; jd <= monthLength(jy, jm); jd++) {
    if (eventsOn({ jy, jm, jd }, filteredEvents.value).length) set.add(jd)
  }
  return set
})

const selectedEvents = computed(() => eventsOn(selected.value, filteredEvents.value))

const upcoming = computed(() =>
  filteredEvents.value
    .map((event) => ({ event, date: nextOccurrence(event, today) }))
    .filter((x): x is { event: CalendarEvent; date: JDate } => x.date !== null)
    .sort((a, b) => jToDate(a.date).getTime() - jToDate(b.date).getTime())
    .slice(0, 8),
)

function subtitleOf(e: CalendarEvent) {
  if (e.subtitle) return e.subtitle
  const cat = categoryOf(e)
  if (cat === 'birthday') return 'تولد دوست'
  return cat === 'occasion' ? 'مناسبت رسمی' : 'مناسبت شخصی'
}

/* -------------------------------------------------------------------------- */
/* Grid helpers                                                               */
/* -------------------------------------------------------------------------- */

function isOutside(date: Date) {
  return dateToJ(date).jm !== current.value.jm
}

function hasEvent(date: Date) {
  return daysWithEvents.value.has(dateToJ(date).jd)
}

function getDayEvents(date: Date): CalendarEvent[] {
  return eventsOn(dateToJ(date), filteredEvents.value)
}

function dayNumberClass(date: Date) {
  const j = dateToJ(date)
  const isSel = sameDay(j, selected.value)
  const hasEv = eventsOn(j, filteredEvents.value).length > 0
  const isTod = sameDay(j, today)
  const isFri = date.getDay() === 5

  if (isSel) {
    return 'bg-black text-white dark:bg-white dark:text-black font-bold shadow-md scale-105'
  }
  if (hasEv) {
    return 'text-accent-500 font-extrabold group-hover:scale-110'
  }
  if (isTod) {
    return 'text-primary-700 font-bold ring-1.5 ring-primary-500'
  }
  if (isFri) {
    return 'text-accent-500/80 font-medium'
  }
  return 'text-primary-600'
}

/* -------------------------------------------------------------------------- */
/* FullCalendar                                                               */
/* -------------------------------------------------------------------------- */

const calendarOptions: CalendarOptions = {
  plugins: [dayGridPlugin, interactionPlugin],
  initialView: 'jalaliMonth',
  initialDate: jToDate({ ...current.value, jd: 1 }),
  views: {
    jalaliMonth: {
      type: 'dayGrid',
      visibleRange: (currentDate: Date) => jalaliMonthRange(currentDate),
    },
  },
  direction: 'rtl',
  firstDay: 6,
  headerToolbar: false,
  height: 'auto',
  fixedWeekCount: false,
  dayCellClassNames: (arg) => (isOutside(arg.date) ? ['is-outside'] : []),
  dateClick: (arg) => {
    if (!isOutside(arg.date)) selected.value = dateToJ(arg.date)
  },
}

function syncCalendar() {
  calendarRef.value?.getApi().gotoDate(jToDate({ ...current.value, jd: 1 }))
}

function changeMonth(delta: 1 | -1) {
  let { jy, jm } = current.value
  jm += delta
  if (jm > 12) {
    jm = 1
    jy++
  } else if (jm < 1) {
    jm = 12
    jy--
  }
  current.value = { jy, jm }
  syncCalendar()
}

function goTo(day: JDate) {
  current.value = { jy: day.jy, jm: day.jm }
  selected.value = { ...day }
  syncCalendar()
}

function goToday() {
  goTo(dateToJ(new Date()))
}

/* -------------------------------------------------------------------------- */
/* Create / edit event                                                        */
/* -------------------------------------------------------------------------- */

const EVENT_ICONS = ['🎂', '🎉', '💍', '🎁', '⭐', '✈️']

interface EventForm {
  title: string
  icon: string
  yearly: boolean
  date: JDate
}

function blankForm(): EventForm {
  return { title: '', icon: EVENT_ICONS[0] as string, yearly: true, date: { ...selected.value } }
}

const sheetOpen = ref(false)
const editingId = ref<CalendarEvent['id'] | null>(null)
const form = ref<EventForm>(blankForm())

const isEditing = computed(() => editingId.value !== null)

const iconChoices = computed(() =>
  EVENT_ICONS.includes(form.value.icon) ? EVENT_ICONS : [form.value.icon, ...EVENT_ICONS],
)

const formDateLabel = computed(() =>
  form.value.yearly ? formatJ(form.value.date) : formatJFull(form.value.date),
)

function isEditable(e: CalendarEvent) {
  return e.source === 'user'
}

function openCreate() {
  editingId.value = null
  form.value = blankForm()
  sheetOpen.value = true
}

function openEdit(e: CalendarEvent) {
  if (!isEditable(e)) return
  editingId.value = e.id
  form.value = {
    title: e.title,
    icon: e.icon,
    yearly: e.repeat === 'yearly',
    date: { jy: e.repeat === 'yearly' ? selected.value.jy : (e.jy ?? selected.value.jy), jm: e.jm, jd: e.jd },
  }
  sheetOpen.value = true
}

function closeSheet() {
  sheetOpen.value = false
}

async function saveEvent() {
  const title = form.value.title.trim()
  if (!title) return

  const { icon, yearly, date } = form.value
  const { jy, jm, jd } = date
  const repeat: CalendarEvent['repeat'] = yearly ? 'yearly' : 'none'

  if (editingId.value !== null) {
    const id = editingId.value
    await $fetch(`/api/v1/calendar/events/${id}`, {
      method: 'PUT',
      body: {
        title,
        icon,
        jy,
        jm,
        jd,
        repeat,
      },
      credentials: 'include',
    })
  } else {
    await $fetch('/api/v1/calendar/events', {
      method: 'POST',
      body: {
        title,
        icon,
        jy,
        jm,
        jd,
        repeat,
      },
      credentials: 'include',
    })
  }

  await refreshEvents()
  sheetOpen.value = false
  goTo(date)
}

/* -------------------------------------------------------------------------- */
/* Delete event                                                               */
/* -------------------------------------------------------------------------- */

const deleteTarget = ref<{ event: CalendarEvent; jy: number } | null>(null)

const deleteIsYearly = computed(() => deleteTarget.value?.event.repeat === 'yearly')

function askDelete(e: CalendarEvent) {
  if (!isEditable(e)) return
  deleteTarget.value = { event: e, jy: selected.value.jy }
}

function askDeleteEditing() {
  const e = events.value.find((x) => x.id === editingId.value)
  if (e) askDelete(e)
}

function cancelDelete() {
  deleteTarget.value = null
}

function finishDelete() {
  deleteTarget.value = null
  sheetOpen.value = false
}

async function deleteAll() {
  const target = deleteTarget.value
  if (!target) return
  await $fetch(`/api/v1/calendar/events/${target.event.id}`, {
    method: 'DELETE',
    credentials: 'include',
  })
  await refreshEvents()
  finishDelete()
}

async function deleteThisYear() {
  const target = deleteTarget.value
  if (!target) return
  await $fetch(`/api/v1/calendar/events/${target.event.id}`, {
    method: 'DELETE',
    query: { year: target.jy },
    credentials: 'include',
  })
  await refreshEvents()
  finishDelete()
}

/* -------------------------------------------------------------------------- */
/* Date picker                                                                */
/* -------------------------------------------------------------------------- */

const picker = ref<{ open: boolean; target: 'page' | 'form' }>({ open: false, target: 'page' })

const pickerSelected = computed(() =>
  picker.value.target === 'form' ? form.value.date : selected.value,
)
const pickerFocus = computed(() =>
  picker.value.target === 'form' ? form.value.date : current.value,
)

function openPicker(target: 'page' | 'form') {
  picker.value = { open: true, target }
}

function onPick(day: JDate) {
  if (picker.value.target === 'form') form.value.date = { ...day }
  else goTo(day)
  picker.value.open = false
}

function pickerHasEvent(day: JDate) {
  return eventsOn(day, filteredEvents.value).length > 0
}
</script>

<template>
  <div class="flex min-h-screen flex-col bg-background-secondary pb-28">
    <div class="mx-auto w-full max-w-5xl lg:max-w-6xl px-4 sm:px-6 lg:px-8 pt-6">
      <!-- Header -->
      <header class="flex items-center justify-between pb-2">
        <div>
          <h1 class="text-xl sm:text-2xl font-bold text-primary-700">تقویم</h1>
          <p class="mt-0.5 text-xs sm:text-sm text-primary-400">مناسبت‌های مهم و تولد دوستان</p>
        </div>

        <button
          type="button"
          class="flex items-center gap-1.5 rounded-full border border-box-300 bg-box-primary px-4 py-2 text-xs sm:text-sm font-medium text-primary-500 transition-all duration-200 hover:bg-box-secondary active:scale-95 shadow-sm"
          @click="goToday"
        >
          <IconToday class="h-4 w-4" />
          امروز
        </button>
      </header>

      <!-- Category filter pills -->
      <div class="mt-3 flex flex-wrap items-center gap-2">
        <button
          v-for="tab in filterTabs"
          :key="tab.key"
          type="button"
          class="rounded-full px-3.5 py-1.5 text-xs font-medium transition active:scale-95"
          :class="
            activeFilter === tab.key
              ? 'bg-accent-500 text-white shadow-sm'
              : 'border border-box-300 bg-box-primary text-primary-500 hover:bg-box-secondary'
          "
          @click="activeFilter = tab.key"
        >
          {{ tab.label }}
        </button>
      </div>

      <!-- Main Responsive Layout: Mobile 1 col, Desktop 2 cols -->
      <div class="mt-4 lg:grid lg:grid-cols-12 lg:gap-8 lg:items-start">
        <!-- Calendar Column (7 cols on desktop) -->
        <div class="lg:col-span-7">
          <!-- Month switcher -->
          <div class="flex items-center justify-between">
            <button
              type="button"
              class="flex h-10 w-10 items-center justify-center rounded-full bg-box-primary text-primary-700 shadow-sm transition active:scale-90 hover:bg-box-secondary"
              aria-label="ماه قبل"
              @click="changeMonth(-1)"
            >
              <IconChevronRight class="h-5 w-5" />
            </button>

            <button
              type="button"
              class="flex flex-col items-center rounded-2xl px-5 py-1.5 text-center transition hover:bg-box-primary active:scale-95"
              aria-label="انتخاب تاریخ"
              @click="openPicker('page')"
            >
              <span class="flex items-center gap-1 text-base sm:text-lg font-bold text-primary-700">
                {{ monthTitle }}
                <IconChevronDown class="h-4 w-4 text-primary-350" />
              </span>
              <span class="text-xs text-primary-350">{{ yearTitle }}</span>
            </button>

            <button
              type="button"
              class="flex h-10 w-10 items-center justify-center rounded-full bg-box-primary text-primary-700 shadow-sm transition active:scale-90 hover:bg-box-secondary"
              aria-label="ماه بعد"
              @click="changeMonth(1)"
            >
              <IconChevronLeft class="h-5 w-5" />
            </button>
          </div>

          <!-- Month grid (Minimal & Airy Card) -->
          <section class="jalali-calendar mt-4 rounded-3xl bg-box-primary p-3 sm:p-5 shadow-sm border border-box-300/60">
            <ClientOnly>
              <FullCalendar ref="calendarRef" :options="calendarOptions">
                <!-- سربرگ روزهای هفته -->
                <template #dayHeaderContent="{ date }">
                  <div class="py-1.5 text-center">
                    <span
                      class="text-xs sm:text-sm font-medium transition-colors"
                      :class="date.getDay() === 5 ? 'text-accent-500 font-semibold' : 'text-primary-350'"
                    >
                      {{ WEEKDAYS_SHORT[date.getDay()] }}
                    </span>
                  </div>
                </template>

                <!-- کاشی مینیمال و انیمیشنی هر روز -->
                <template #dayCellContent="{ date }">
                  <div
                    v-if="!isOutside(date)"
                    class="day-cell group relative flex flex-col items-center justify-center py-1 transition-all duration-200"
                    :class="{ 'has-occasion': hasEvent(date) }"
                  >
                    <!-- دایره شماره روز -->
                    <span
                      class="flex h-9 w-9 sm:h-10 sm:w-10 items-center justify-center rounded-2xl sm:rounded-full text-sm sm:text-base transition-all duration-300 ease-out group-hover:bg-box-secondary/80 group-active:scale-95"
                      :class="dayNumberClass(date)"
                    >
                      {{ toFa(dateToJ(date).jd) }}
                    </span>

                    <!-- نشانگر مینیمال مناسبت با انیمیشن شناور و تعاملی -->
                    <div class="h-4 flex items-center justify-center pt-0.5">
                      <span
                        v-if="getDayEvents(date).length"
                        class="occasion-badge inline-flex items-center gap-0.5 justify-center text-xs sm:text-sm select-none"
                        :title="getDayEvents(date).map(e => e.title).join(' | ')"
                      >
                        <span>{{ getDayEvents(date)[0]?.icon }}</span>
                        <span
                          v-if="getDayEvents(date).length > 1"
                          class="text-[9px] font-bold text-accent-500"
                        >
                          +{{ toFa(getDayEvents(date).length - 1) }}
                        </span>
                      </span>
                      <span
                        v-else-if="sameDay(dateToJ(date), today) && !sameDay(dateToJ(date), selected)"
                        class="h-1 w-1 rounded-full bg-primary-400"
                      />
                      <span v-else class="h-1 w-1 rounded-full bg-transparent" />
                    </div>
                  </div>
                </template>
              </FullCalendar>

              <template #fallback>
                <div class="h-72 animate-pulse rounded-2xl bg-box-secondary"></div>
              </template>
            </ClientOnly>
          </section>
        </div>

        <!-- Events Column (5 cols on desktop) -->
        <div class="mt-8 lg:mt-0 lg:col-span-5 flex flex-col gap-6">
          <!-- Selected day events -->
          <section>
            <div class="flex items-center justify-between">
              <button
                type="button"
                class="flex items-center gap-1.5 text-sm sm:text-base font-semibold text-primary-500 hover:text-accent-500 transition"
                aria-label="انتخاب تاریخ"
                @click="openPicker('page')"
              >
                مناسبت‌های {{ formatJ(selected) }}
                <IconCalendar class="h-4 w-4 text-primary-350" />
              </button>

              <button
                type="button"
                class="flex items-center gap-1 text-xs sm:text-sm font-medium text-accent-500 hover:underline"
                @click="openCreate"
              >
                <IconPlus class="h-4 w-4" />
                افزودن مناسبت
              </button>
            </div>

            <div v-if="selectedEvents.length" class="mt-3 flex flex-col gap-3">
              <div
                v-for="e in selectedEvents"
                :key="e.id"
                class="flex items-center gap-1 rounded-2xl bg-box-primary shadow-sm border border-box-300/40 hover:shadow-md transition"
              >
                <!-- User events open the edit sheet; admin events are read-only -->
                <component
                  :is="isEditable(e) ? 'button' : 'div'"
                  v-bind="isEditable(e) ? { type: 'button', 'aria-label': `ویرایش ${e.title}` } : {}"
                  class="flex min-w-0 flex-1 items-center gap-3 rounded-2xl p-3 text-start"
                  :class="isEditable(e) ? 'transition active:scale-[0.98]' : ''"
                  @click="openEdit(e)"
                >
                  <div
                    class="flex h-11 w-11 flex-shrink-0 items-center justify-center rounded-xl bg-box-secondary text-xl shadow-inner"
                  >
                    {{ e.icon }}
                  </div>

                  <div class="min-w-0 flex-1">
                    <p class="truncate text-sm font-semibold text-primary-500">{{ e.title }}</p>
                    <p class="text-[11px] text-primary-350">{{ subtitleOf(e) }}</p>
                  </div>

                  <IconPencil v-if="isEditable(e)" class="h-4 w-4 flex-shrink-0 text-primary-350" />
                </component>

                <button
                  v-if="isEditable(e)"
                  type="button"
                  class="me-2 flex h-9 w-9 flex-shrink-0 items-center justify-center rounded-full text-red-600 transition hover:bg-red-50 dark:hover:bg-red-950 active:scale-90"
                  :aria-label="`حذف ${e.title}`"
                  @click="askDelete(e)"
                >
                  <IconTrash class="h-5 w-5" />
                </button>
              </div>
            </div>

            <div
              v-else
              class="mt-3 flex flex-col items-center rounded-2xl bg-box-primary px-4 py-8 text-center shadow-sm border border-box-300/40"
            >
              <span class="text-3xl">✨</span>
              <p class="mt-2 text-sm font-medium text-primary-500">مناسبت خاصی نیست</p>
              <p class="mt-1 text-xs text-primary-350">برای این روز هنوز مناسبتی ثبت نشده.</p>
            </div>
          </section>

          <!-- Upcoming events -->
          <section>
            <div>
              <h2 class="text-sm sm:text-base font-semibold text-primary-500">مناسبت‌های پیش رو</h2>
            </div>

            <div class="mt-3 flex flex-col gap-3">
              <button
                v-for="{ event, date } in upcoming"
                :key="`${event.id}-${date.jy}`"
                type="button"
                class="flex items-center gap-3 rounded-2xl bg-box-primary p-3 text-start shadow-sm border border-box-300/40 transition hover:shadow-md active:scale-[0.98]"
                @click="goTo(date)"
              >
                <div
                  class="flex h-11 w-11 flex-shrink-0 items-center justify-center rounded-xl bg-box-secondary text-xl shadow-inner"
                >
                  {{ event.icon }}
                </div>

                <div class="min-w-0 flex-1">
                  <p class="truncate text-sm font-semibold text-primary-500">{{ event.title }}</p>
                  <p class="text-[11px] text-primary-350">{{ subtitleOf(event) }}</p>
                </div>

                <div class="flex flex-col items-center leading-tight">
                  <span class="text-base font-bold text-primary-700">{{ toFa(date.jd) }}</span>
                  <span class="text-[11px] text-primary-350">{{ JALALI_MONTHS[date.jm - 1] }}</span>
                </div>

                <IconChevronLeft class="h-4 w-4 flex-shrink-0 text-primary-350" />
              </button>

              <p v-if="!upcoming.length" class="py-4 text-center text-xs text-primary-350">
                مناسبت پیش‌رویی ثبت نشده.
              </p>
            </div>
          </section>
        </div>
      </div>
    </div>

    <!-- Add event sheet / modal -->
    <Transition
      enter-active-class="transition-opacity duration-200"
      leave-active-class="transition-opacity duration-150"
      enter-from-class="opacity-0"
      leave-to-class="opacity-0"
    >
      <div
        v-if="sheetOpen"
        class="fixed inset-0 z-[60] bg-black/40 backdrop-blur-sm"
        @click="closeSheet"
      ></div>
    </Transition>

    <Transition
      enter-active-class="transition duration-250 ease-out"
      leave-active-class="transition duration-200 ease-in"
      enter-from-class="translate-y-full sm:translate-y-4 sm:opacity-0"
      leave-to-class="translate-y-full sm:translate-y-4 sm:opacity-0"
    >
      <div
        v-if="sheetOpen"
        class="fixed inset-x-0 bottom-0 z-[70] sm:inset-auto sm:left-1/2 sm:top-1/2 sm:-translate-x-1/2 sm:-translate-y-1/2 sm:w-full sm:max-w-lg rounded-t-[2rem] sm:rounded-3xl border border-box-300 bg-box-primary px-5 pb-8 pt-5 shadow-2xl"
        role="dialog"
        aria-modal="true"
        :aria-label="isEditing ? 'ویرایش مناسبت' : 'افزودن مناسبت'"
      >
        <div class="mx-auto h-1 w-10 rounded-full bg-box-300 sm:hidden"></div>

        <h3 class="mt-4 text-base font-bold text-primary-700">
          {{ isEditing ? 'ویرایش مناسبت' : 'افزودن مناسبت' }}
        </h3>

        <input
          v-model="form.title"
          type="text"
          maxlength="40"
          placeholder="عنوان مناسبت"
          class="mt-4 w-full rounded-xl border border-box-300 bg-box-secondary px-3.5 py-3 text-sm text-primary-500 outline-none placeholder:text-primary-350 focus:border-accent-500"
          @keydown.enter="saveEvent"
        />

        <button
          type="button"
          class="mt-3 flex w-full items-center justify-between rounded-xl border border-box-300 bg-box-secondary px-3.5 py-3 text-sm text-primary-500 transition active:scale-[0.99]"
          aria-label="انتخاب تاریخ مناسبت"
          @click="openPicker('form')"
        >
          <span class="flex items-center gap-2 text-primary-400">
            <IconCalendar class="h-4 w-4" />
            تاریخ
          </span>
          <span class="font-medium">{{ formDateLabel }}</span>
        </button>

        <div class="mt-4 flex flex-wrap gap-2">
          <button
            v-for="icon in iconChoices"
            :key="icon"
            type="button"
            class="flex h-11 w-11 items-center justify-center rounded-xl text-xl transition active:scale-90"
            :class="
              form.icon === icon
                ? 'bg-box-secondary ring-2 ring-accent-500 ring-offset-2'
                : 'bg-box-secondary hover:bg-box-tertiary'
            "
            :aria-pressed="form.icon === icon"
            @click="form.icon = icon"
          >
            {{ icon }}
          </button>
        </div>

        <label class="mt-4 flex cursor-pointer items-center gap-2 text-sm text-primary-500">
          <input v-model="form.yearly" type="checkbox" class="h-4 w-4 accent-accent-500" />
          هر سال تکرار شود
        </label>

        <p v-if="isEditing && form.yearly" class="mt-1.5 text-xs text-primary-350">
          تغییرات برای همه‌ی سال‌ها اعمال می‌شود.
        </p>

        <div class="mt-6 flex gap-3">
          <button
            type="button"
            class="flex-1 rounded-full bg-accent-500 py-3 text-sm font-semibold text-white transition active:scale-95 hover:bg-accent-600 disabled:opacity-40"
            :disabled="!form.title.trim()"
            @click="saveEvent"
          >
            ذخیره
          </button>

          <button
            type="button"
            class="flex-1 rounded-full border border-box-300 bg-box-primary py-3 text-sm font-medium text-primary-500 transition hover:bg-box-secondary active:scale-95"
            @click="closeSheet"
          >
            انصراف
          </button>
        </div>

        <button
          v-if="isEditing"
          type="button"
          class="mx-auto mt-4 flex items-center gap-1.5 text-xs font-medium text-red-600 hover:underline"
          @click="askDeleteEditing"
        >
          <IconTrash class="h-4 w-4" />
          حذف مناسبت
        </button>
      </div>
    </Transition>

    <!-- Date picker (calendar navigation + the form's date field) -->
    <JalaliDatePicker
      v-model:open="picker.open"
      :selected="pickerSelected"
      :focus="pickerFocus"
      :has-event="pickerHasEvent"
      @select="onPick"
    />

    <!-- Delete confirmation dialog -->
    <Transition
      enter-active-class="transition-opacity duration-200"
      leave-active-class="transition-opacity duration-150"
      enter-from-class="opacity-0"
      leave-to-class="opacity-0"
    >
      <div
        v-if="deleteTarget"
        class="fixed inset-0 z-[100] flex items-center justify-center bg-black/40 p-4 sm:p-6 backdrop-blur-sm"
        @click.self="cancelDelete"
      >
        <div
          class="w-full max-w-sm rounded-3xl border border-box-300 bg-box-primary p-6 shadow-2xl"
          role="alertdialog"
          aria-modal="true"
          aria-labelledby="delete-title"
        >
          <h3 id="delete-title" class="text-base font-bold text-primary-700">
            حذف «{{ deleteTarget.event.title }}»
          </h3>
          <p class="mt-2 text-xs leading-6 text-primary-400">
            {{
              deleteIsYearly
                ? 'این مناسبت هر سال تکرار می‌شود. کدام‌یک حذف شود؟'
                : 'این مناسبت حذف شود؟ این کار قابل بازگشت نیست.'
            }}
          </p>

          <div class="mt-5 flex flex-col gap-2">
            <template v-if="deleteIsYearly">
              <button
                type="button"
                class="rounded-full border border-box-300 bg-box-primary py-2.5 text-sm font-medium text-primary-500 transition hover:bg-box-secondary active:scale-95"
                @click="deleteThisYear"
              >
                فقط سال {{ toFa(deleteTarget.jy) }}
              </button>
              <button
                type="button"
                class="rounded-full bg-red-600 py-2.5 text-sm font-medium text-white transition active:scale-95 hover:bg-red-700"
                @click="deleteAll"
              >
                حذف از همه‌ی سال‌ها
              </button>
            </template>

            <button
              v-else
              type="button"
              class="rounded-full bg-red-600 py-2.5 text-sm font-medium text-white transition active:scale-95 hover:bg-red-700"
              @click="deleteAll"
            >
              حذف
            </button>

            <button
              type="button"
              class="rounded-full py-2.5 text-sm font-medium text-primary-400 transition hover:bg-box-secondary active:scale-95"
              @click="cancelDelete"
            >
              انصراف
            </button>
          </div>
        </div>
      </div>
    </Transition>

    <BottomNav />
  </div>
</template>

<style scoped>
/* Strip FullCalendar's default chrome so the grid sits cleanly inside the card */
.jalali-calendar :deep(.fc) {
  --fc-border-color: transparent;
  --fc-page-bg-color: transparent;
  --fc-today-bg-color: transparent;
  --fc-neutral-bg-color: transparent;
  font-family: inherit;
}

.jalali-calendar :deep(.fc-scrollgrid),
.jalali-calendar :deep(.fc-scrollgrid td),
.jalali-calendar :deep(.fc-scrollgrid th) {
  border: 0;
}

.jalali-calendar :deep(.fc-col-header) {
  border-bottom: 1px solid var(--theme-box-300);
  margin-bottom: 6px;
}

.jalali-calendar :deep(.fc-col-header-cell-cushion) {
  padding: 0.35rem 0 0.5rem 0;
  text-decoration: none;
}

.jalali-calendar :deep(.fc-daygrid-day-frame) {
  min-height: 0;
  padding: 1px 0;
}

.jalali-calendar :deep(.fc-daygrid-day-top) {
  flex-direction: row;
  justify-content: center;
  width: 100%;
}

.jalali-calendar :deep(.fc-daygrid-day-number) {
  width: 100%;
  padding: 0;
  color: inherit;
  text-decoration: none;
  cursor: pointer;
}

/* Events are shown inside custom dayCellContent slot, not FullCalendar bars */
.jalali-calendar :deep(.fc-daygrid-day-events),
.jalali-calendar :deep(.fc-daygrid-day-bottom) {
  display: none;
}

.jalali-calendar :deep(.is-outside) {
  pointer-events: none;
  opacity: 0;
}

/* انیمیشن شناور ظریف برای ایموجی مناسبت‌ها */
@keyframes subtle-float {
  0%, 100% {
    transform: translateY(0) scale(1);
  }
  50% {
    transform: translateY(-2.5px) scale(1.08);
  }
}

.occasion-badge {
  animation: subtle-float 2.4s ease-in-out infinite;
  transition: transform 0.25s cubic-bezier(0.34, 1.56, 0.64, 1);
  filter: drop-shadow(0 2px 4px rgba(0, 0, 0, 0.08));
}

.day-cell:hover .occasion-badge {
  animation: none;
  transform: translateY(-3px) scale(1.3) rotate(8deg);
}
</style>
