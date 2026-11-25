/** ۱۴۰۰۰۰۰۰ → ۱۴.۰۰۰.۰۰۰ (مثل طرح) */
export const formatPrice = (n: number) =>
  n.toLocaleString('fa-IR').replace(/[٬,]/g, '.');

export const faNum = (n: number) => n.toLocaleString('fa-IR');
