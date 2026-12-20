export type ImageCropMode = 'avatar' | 'cover' | 'wishlist';

export const MAX_RAW_IMAGE_BYTES = 25 * 1024 * 1024;
export const MAX_UPLOAD_IMAGE_BYTES = 10 * 1024 * 1024;
export const IMAGE_UPLOAD_TIMEOUT_MS = 45_000;
// Using 'image/*' lets mobile OS pickers (especially iOS Photos) auto-convert HEIC -> JPEG natively
// before handing bytes to JS, while still allowing raw HEIC decoding via fallback if ever passed.
export const IMAGE_FILE_ACCEPT = 'image/*';

const MAX_EDITOR_DIMENSION = 1920;
const TARGET_OPTIMIZED_UPLOAD_BYTES = 750 * 1024;

const HEIC_MIME_TYPES = new Set([
  'image/heic',
  'image/heif',
  'image/heic-sequence',
  'image/heif-sequence',
]);

const SERVER_DIRECT_SAFE_MIME_TYPES = new Set([
  'image/jpeg',
  'image/png',
  'image/webp',
]);

export interface PreparedEditorImage {
  src: string;
  fileName: string;
  isGif: boolean;
  wasConvertedFromHeic: boolean;
  originalFile: File;
  ownsBlobUrl: boolean;
}

function containsPersianText(value: string): boolean {
  return /[\u0600-\u06FF]/.test(value);
}

function getHttpStatusCode(err: unknown): number | undefined {
  if (!err || typeof err !== 'object') return undefined;
  const e = err as {
    statusCode?: number;
    status?: number;
    response?: { status?: number };
    data?: { statusCode?: number; status?: number };
  };
  return e.statusCode ?? e.status ?? e.response?.status ?? e.data?.statusCode ?? e.data?.status;
}

/**
 * Translates API, network, timeout, offline, and file-reader errors into clear everyday Persian messages.
 */
export function extractApiErrorMessage(err: unknown, fallback: string): string {
  if (import.meta.client && typeof navigator !== 'undefined' && navigator.onLine === false) {
    return 'اتصال اینترنت شما قطع است. لطفاً اینترنت خود را بررسی کنید و دوباره تلاش کنید.';
  }

  const fetchErr = err as {
    name?: string;
    message?: string;
    cause?: { name?: string; message?: string };
    data?: { message?: string };
  };

  const apiMessage = fetchErr?.data?.message?.trim();
  if (apiMessage && containsPersianText(apiMessage)) {
    return apiMessage;
  }

  const status = getHttpStatusCode(err);
  if (status === 413) {
    return 'حجم عکس برای ارسال به سرور زیاد است. لطفاً عکس سبک‌تری انتخاب کنید.';
  }
  if (status === 401 || status === 403) {
    return 'نشست کاربری شما منقضی شده است؛ لطفاً دوباره وارد حساب خود شوید.';
  }
  if (status === 408 || status === 504) {
    return 'به دلیل کندی یا قطعی اینترنت، ارتباط قطع شد. لطفاً دوباره تلاش کنید.';
  }
  if (status === 429) {
    return 'تعداد تلاش‌ها زیاد بوده است؛ لطفاً چند ثانیه صبر کنید و دوباره امتحان کنید.';
  }
  if (status === 502 || status === 503) {
    return 'سرور موقتاً در دسترس نیست. لطفاً چند لحظه دیگر دوباره تلاش کنید.';
  }
  if (status !== undefined && status >= 500) {
    return 'مشکلی در سرور پیش آمد؛ لطفاً لحظاتی دیگر دوباره تلاش کنید.';
  }

  const errorName = fetchErr?.name || fetchErr?.cause?.name || '';
  const rawMessage = `${fetchErr?.message ?? ''} ${fetchErr?.cause?.message ?? ''}`.trim();

  if (errorName === 'NotReadableError') {
    return 'امکان خواندن این عکس از حافظه گوشی وجود نداشت. اگر عکس در فضای ابری است، ابتدا آن را دانلود کنید.';
  }

  if (
    errorName === 'TimeoutError' ||
    errorName === 'AbortError' ||
    /timeout|timed out|aborted/i.test(rawMessage)
  ) {
    return 'سرعت اینترنت پایین است و زمان ارسال تمام شد. لطفاً اتصال را بررسی کرده و دوباره تلاش کنید.';
  }

  if (
    /failed to fetch|networkerror|network request failed|fetch error|load failed|err_network|err_internet_disconnected|econnrefused|econnreset|etimedout/i.test(
      rawMessage
    )
  ) {
    return 'خطا در اتصال به اینترنت یا سرور! لطفاً اینترنت خود را بررسی کنید و دوباره تلاش کنید.';
  }

  if (rawMessage && containsPersianText(rawMessage)) {
    return rawMessage;
  }

  return fallback;
}

/**
 * Revokes an object URL created with URL.createObjectURL without touching server URLs.
 */
export function revokeObjectUrlSafely(url?: string | null): void {
  if (import.meta.client && url && url.startsWith('blob:')) {
    URL.revokeObjectURL(url);
  }
}

export function isHeicOrHeifCandidate(file: File): boolean {
  const mime = file.type.trim().toLowerCase();
  return HEIC_MIME_TYPES.has(mime) || /\.(heic|heif)$/i.test(file.name);
}

export function isGifCandidate(file: File): boolean {
  const mime = file.type.trim().toLowerCase();
  return mime === 'image/gif' || /\.gif$/i.test(file.name);
}

function replaceFileExtension(fileName: string, nextExtension: string): string {
  const stripped = fileName.replace(/\.[^/.]+$/, '').trim();
  return `${stripped || 'image'}${nextExtension}`;
}

async function hasStandardBrowserImageSignature(file: File): Promise<boolean> {
  if (file.size < 4) return false;
  const header = new Uint8Array(await file.slice(0, 12).arrayBuffer());

  // JPEG: FF D8 FF
  if (header[0] === 0xff && header[1] === 0xd8 && header[2] === 0xff) {
    return true;
  }

  // PNG: 89 50 4E 47 0D 0A 1A 0A
  if (
    header.length >= 8 &&
    header[0] === 0x89 &&
    header[1] === 0x50 &&
    header[2] === 0x4e &&
    header[3] === 0x47 &&
    header[4] === 0x0d &&
    header[5] === 0x0a &&
    header[6] === 0x1a &&
    header[7] === 0x0a
  ) {
    return true;
  }

  // GIF: GIF8
  if (
    header[0] === 0x47 &&
    header[1] === 0x49 &&
    header[2] === 0x46 &&
    header[3] === 0x38
  ) {
    return true;
  }

  // WebP: RIFF....WEBP
  if (
    header.length >= 12 &&
    header[0] === 0x52 &&
    header[1] === 0x49 &&
    header[2] === 0x46 &&
    header[3] === 0x46 &&
    header[8] === 0x57 &&
    header[9] === 0x45 &&
    header[10] === 0x42 &&
    header[11] === 0x50
  ) {
    return true;
  }

  return false;
}

function canvasToBlob(canvas: HTMLCanvasElement, type: string, quality: number): Promise<Blob | null> {
  return new Promise((resolve) => {
    canvas.toBlob((blob) => resolve(blob), type, quality);
  });
}

async function encodeCanvasBestEffort(
  canvas: HTMLCanvasElement,
  candidates: Array<{ mime: 'image/webp' | 'image/jpeg'; ext: '.webp' | '.jpg' }>,
  qualities: number[],
  targetMaxBytes: number
): Promise<{ blob: Blob; mime: 'image/webp' | 'image/jpeg'; ext: '.webp' | '.jpg' } | null> {
  let fallbackCandidate: { blob: Blob; mime: 'image/webp' | 'image/jpeg'; ext: '.webp' | '.jpg' } | null = null;

  for (const candidate of candidates) {
    for (const quality of qualities) {
      const blob = await canvasToBlob(canvas, candidate.mime, quality);
      if (!blob || blob.size <= 0) continue;

      // Some browsers silently fall back to PNG if WebP encoding is unsupported; skip to JPEG in that case.
      if (candidate.mime === 'image/webp' && blob.type !== 'image/webp') {
        break;
      }

      const entry = { blob, mime: candidate.mime, ext: candidate.ext };
      if (!fallbackCandidate && blob.size <= MAX_UPLOAD_IMAGE_BYTES) {
        fallbackCandidate = entry;
      }

      if (blob.size <= targetMaxBytes) {
        return entry;
      }
    }
  }

  return fallbackCandidate;
}

function loadImageElement(src: string): Promise<HTMLImageElement> {
  return new Promise((resolve, reject) => {
    const img = new Image();
    img.onload = () => {
      if (img.naturalWidth <= 0 || img.naturalHeight <= 0) {
        reject(new Error('این تصویر خراب یا قابل نمایش نیست.'));
        return;
      }
      resolve(img);
    };
    img.onerror = () =>
      reject(new Error('این فایل تصویر سالم نیست یا فرمت آن توسط مرورگر پشتیبانی نمی‌شود.'));
    img.src = src;
  });
}

/**
 * Downscales oversized non-GIF camera photos (or converts non-standard browser-readable formats like BMP/AVIF
 * into WebP/JPEG) before feeding them into the cropper so mobile browsers stay fast and never exceed canvas limits.
 */
async function createFastEditorBlobUrl(
  sourceBlob: Blob,
  forceNormalizeFormat = false
): Promise<string> {
  const rawUrl = URL.createObjectURL(sourceBlob);

  let bitmap: ImageBitmap | null = null;
  let width = 0;
  let height = 0;

  try {
    if (typeof createImageBitmap === 'function') {
      bitmap = await createImageBitmap(sourceBlob, { imageOrientation: 'from-image' }).catch(() => null);
      if (bitmap) {
        width = bitmap.width;
        height = bitmap.height;
      }
    }

    if (!bitmap) {
      const img = await loadImageElement(rawUrl);
      width = img.naturalWidth;
      height = img.naturalHeight;

      if (!forceNormalizeFormat && Math.max(width, height) <= MAX_EDITOR_DIMENSION) {
        return rawUrl;
      }

      const scale = Math.min(1, MAX_EDITOR_DIMENSION / Math.max(width, height));
      const canvas = document.createElement('canvas');
      canvas.width = Math.max(1, Math.round(width * scale));
      canvas.height = Math.max(1, Math.round(height * scale));
      const ctx = canvas.getContext('2d');
      if (!ctx) {
        URL.revokeObjectURL(rawUrl);
        throw new Error('مرورگر نتوانست تصویر را برای ویرایش آماده کند.');
      }

      ctx.drawImage(img, 0, 0, canvas.width, canvas.height);
      const encoded = await encodeCanvasBestEffort(
        canvas,
        [
          { mime: 'image/webp', ext: '.webp' },
          { mime: 'image/jpeg', ext: '.jpg' },
        ],
        [0.9],
        MAX_UPLOAD_IMAGE_BYTES
      );
      if (!encoded) {
        URL.revokeObjectURL(rawUrl);
        throw new Error('آماده‌سازی تصویر ناموفق بود. لطفاً عکس دیگری انتخاب کنید.');
      }

      URL.revokeObjectURL(rawUrl);
      return URL.createObjectURL(encoded.blob);
    }

    if (!forceNormalizeFormat && Math.max(width, height) <= MAX_EDITOR_DIMENSION) {
      bitmap.close();
      return rawUrl;
    }

    const scale = Math.min(1, MAX_EDITOR_DIMENSION / Math.max(width, height));
    const canvas = document.createElement('canvas');
    canvas.width = Math.max(1, Math.round(width * scale));
    canvas.height = Math.max(1, Math.round(height * scale));
    const ctx = canvas.getContext('2d');
    if (!ctx) {
      bitmap.close();
      URL.revokeObjectURL(rawUrl);
      throw new Error('مرورگر نتوانست تصویر را برای ویرایش آماده کند.');
    }

    ctx.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
    bitmap.close();
    bitmap = null;

    const encoded = await encodeCanvasBestEffort(
      canvas,
      [
        { mime: 'image/webp', ext: '.webp' },
        { mime: 'image/jpeg', ext: '.jpg' },
      ],
      [0.9],
      MAX_UPLOAD_IMAGE_BYTES
    );
    if (!encoded) {
      URL.revokeObjectURL(rawUrl);
      throw new Error('آماده‌سازی تصویر ناموفق بود. لطفاً عکس دیگری انتخاب کنید.');
    }

    URL.revokeObjectURL(rawUrl);
    return URL.createObjectURL(encoded.blob);
  } catch (err) {
    bitmap?.close();
    URL.revokeObjectURL(rawUrl);
    if (err instanceof Error && containsPersianText(err.message)) {
      throw err;
    }
    throw new Error('امکان باز کردن این تصویر وجود ندارد. لطفاً عکس سالم دیگری انتخاب کنید.');
  }
}

async function canBrowserDecodeNatively(file: File): Promise<boolean> {
  if (typeof createImageBitmap === 'function') {
    try {
      const bitmap = await createImageBitmap(file);
      const valid = bitmap.width > 0 && bitmap.height > 0;
      bitmap.close();
      if (valid) return true;
    } catch {
      // Fall back to WASM HEIC decoder below.
    }
  }
  return false;
}

/**
 * Validates a user-selected image file (up to 25MB raw), converts HEIC/HEIF or exotic image formats,
 * and pre-scales oversized photos for smooth cropping across mobile and desktop browsers.
 */
export async function prepareImageFileForEditor(file: File): Promise<PreparedEditorImage> {
  if (!import.meta.client) {
    throw new Error('پردازش تصویر فقط در مرورگر امکان‌پذیر است.');
  }

  if (file.size <= 0) {
    throw new Error('فایل انتخاب‌شده خالی یا خراب است.');
  }

  if (file.size > MAX_RAW_IMAGE_BYTES) {
    throw new Error('حجم عکس خام نباید بیشتر از ۲۵ مگابایت باشد.');
  }

  const mime = file.type.trim().toLowerCase();
  const heicHint = isHeicOrHeifCandidate(file);
  const genericOrEmptyMime = !mime || mime === 'application/octet-stream';

  if (mime === 'image/svg+xml' || /\.svg$/i.test(file.name)) {
    throw new Error('فایل‌های برداری (SVG) پشتیبانی نمی‌شوند. لطفاً یک عکس معمولی انتخاب کنید.');
  }

  if (mime && !mime.startsWith('image/') && !heicHint && !genericOrEmptyMime) {
    throw new Error('این فایل عکس نیست! لطفاً یک تصویر (مثل JPG، PNG، WebP یا عکس گوشی) انتخاب کنید.');
  }

  const isGif = isGifCandidate(file);
  if (isGif) {
    if (!(await hasStandardBrowserImageSignature(file))) {
      throw new Error('فایل GIF انتخاب‌شده خراب یا نامعتبر است.');
    }
    return {
      src: URL.createObjectURL(file),
      fileName: file.name || 'image.gif',
      isGif: true,
      wasConvertedFromHeic: false,
      originalFile: file,
      ownsBlobUrl: true,
    };
  }

  // Check standard signatures first (<1ms) so JPG/PNG/WebP files with missing MIME never load heic-to WASM.
  const hasStandardSignature = await hasStandardBrowserImageSignature(file);
  if (!hasStandardSignature && (heicHint || genericOrEmptyMime)) {
    let detectedHeic = false;
    try {
      const { isHeic, heicTo } = await import('heic-to/csp');
      detectedHeic = await isHeic(file).catch(() => false);

      if (detectedHeic || heicHint) {
        if (await canBrowserDecodeNatively(file)) {
          return {
            src: await createFastEditorBlobUrl(file, true),
            fileName: replaceFileExtension(file.name, '.webp'),
            isGif: false,
            wasConvertedFromHeic: true,
            originalFile: file,
            ownsBlobUrl: true,
          };
        }

        const convertedBlob = await heicTo({
          blob: file,
          type: 'image/jpeg',
          quality: 0.9,
        });
        return {
          src: await createFastEditorBlobUrl(convertedBlob),
          fileName: replaceFileExtension(file.name, '.jpg'),
          isGif: false,
          wasConvertedFromHeic: true,
          originalFile: file,
          ownsBlobUrl: true,
        };
      }
    } catch (err) {
      if (err instanceof Error && containsPersianText(err.message)) {
        throw err;
      }
      if (detectedHeic || heicHint) {
        throw new Error('تبدیل عکس آیفون (HEIC) انجام نشد. لطفاً عکس دیگری انتخاب کنید یا فرمت عکس را به JPG تغییر دهید.');
      }
      throw new Error('برای آماده‌سازی این فرمت عکس به اینترنت نیاز است؛ لطفاً اتصال اینترنت را چک کنید.');
    }

    throw new Error('فایل انتخاب‌شده یک تصویر معتبر نیست.');
  }

  // Convert non-JPG/PNG/WebP browser-decodable images (e.g. AVIF/BMP) to WebP/JPEG so the server accepts them.
  const shouldNormalizeFormat = !hasStandardSignature || (!SERVER_DIRECT_SAFE_MIME_TYPES.has(mime) && !genericOrEmptyMime);

  return {
    src: await createFastEditorBlobUrl(file, shouldNormalizeFormat),
    fileName: file.name || 'image.webp',
    isGif: false,
    wasConvertedFromHeic: false,
    originalFile: file,
    ownsBlobUrl: true,
  };
}

/**
 * Validates an uncropped file (such as an animated GIF skipped from cropping)
 * against the server's 10MB upload limit.
 */
export function validateRawImageForDirectUpload(file: File): string | null {
  if (file.size <= 0) {
    return 'فایل انتخاب‌شده خالی است.';
  }

  if (file.size > MAX_UPLOAD_IMAGE_BYTES) {
    return 'حجم تصویر بدون برش نباید بیشتر از ۱۰ مگابایت باشد.';
  }

  return null;
}

/**
 * Encodes a cropped canvas into a compact, fast-uploading WebP (or JPEG fallback)
 * File guaranteed to be within the server's 10MB limit.
 */
export async function exportCanvasToImageFile(
  canvas: HTMLCanvasElement,
  sourceFileName: string
): Promise<File> {
  const result = await encodeCanvasBestEffort(
    canvas,
    [
      { mime: 'image/webp', ext: '.webp' },
      { mime: 'image/jpeg', ext: '.jpg' },
    ],
    [0.85, 0.74, 0.62],
    TARGET_OPTIMIZED_UPLOAD_BYTES
  );

  if (result) {
    return new File([result.blob], replaceFileExtension(sourceFileName, result.ext), {
      type: result.mime,
    });
  }

  throw new Error('حجم تصویر نهایی پس از برش نباید بیشتر از ۱۰ مگابایت باشد.');
}

/**
 * Prepares any user-selected image (including HEIC/HEIF or oversized photos) for
 * direct upload without requiring a square/aspect crop modal (e.g. feedback screenshots).
 */
export async function prepareDirectImageUploadFile(file: File): Promise<File> {
  const prepared = await prepareImageFileForEditor(file);

  try {
    if (prepared.isGif) {
      const gifError = validateRawImageForDirectUpload(prepared.originalFile);
      if (gifError) {
        throw new Error(gifError);
      }
      return prepared.originalFile;
    }

    const res = await fetch(prepared.src);
    const blob = await res.blob();
    if (blob.size <= 0 || blob.size > MAX_UPLOAD_IMAGE_BYTES) {
      throw new Error('حجم تصویر نباید بیشتر از ۱۰ مگابایت باشد.');
    }

    const mime = blob.type || prepared.originalFile.type || 'image/jpeg';
    const ext =
      mime === 'image/png'
        ? '.png'
        : mime === 'image/webp'
          ? '.webp'
          : '.jpg';

    return new File([blob], replaceFileExtension(prepared.fileName, ext), {
      type: mime,
    });
  } finally {
    if (prepared.ownsBlobUrl) {
      revokeObjectUrlSafely(prepared.src);
    }
  }
}
