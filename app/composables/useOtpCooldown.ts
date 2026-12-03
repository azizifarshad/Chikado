import { computed, onUnmounted, ref } from 'vue';

export const OTP_RESEND_COOLDOWN_SECONDS = 90;

/**
 * Manages the resend cooldown countdown timer for OTP verification steps.
 */
export function useOtpCooldown(defaultSeconds = OTP_RESEND_COOLDOWN_SECONDS) {
  const remainingSeconds = ref(0);
  let timerId: ReturnType<typeof setInterval> | null = null;

  function clearTimer() {
    if (timerId !== null) {
      clearInterval(timerId);
      timerId = null;
    }
  }

  function start(seconds = defaultSeconds) {
    clearTimer();
    remainingSeconds.value = Math.max(0, Math.floor(seconds));
    if (remainingSeconds.value <= 0) return;

    timerId = setInterval(() => {
      if (remainingSeconds.value <= 1) {
        remainingSeconds.value = 0;
        clearTimer();
        return;
      }
      remainingSeconds.value -= 1;
    }, 1000);
  }

  function reset() {
    clearTimer();
    remainingSeconds.value = 0;
  }

  onUnmounted(() => {
    clearTimer();
  });

  const canResend = computed(() => remainingSeconds.value <= 0);

  return {
    remainingSeconds,
    canResend,
    start,
    reset,
  };
}
