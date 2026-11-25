/** برگشت به صفحه قبل؛ اگر تاریخچه‌ای نبود (لینک مستقیم) به fallback می‌رود */
export function useGoBack(fallback: string) {
  const router = useRouter();
  return () =>
    window.history.length > 1 ? router.back() : navigateTo(fallback);
}
