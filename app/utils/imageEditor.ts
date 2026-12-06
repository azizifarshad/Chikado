export type ImageCropMode = 'avatar' | 'cover' | 'wishlist';

export const MAX_RAW_IMAGE_BYTES = 25 * 1024 * 1024;
export const MAX_UPLOAD_IMAGE_BYTES = 10 * 1024 * 1024;
export const IMAGE_FILE_ACCEPT = 'image/*,.heic,.heif,image/heic,image/heif';

const HEIC_MIME_TYPES = new Set([
  'image/heic',
  'image/heif',
  'image/heic-sequence',
  'image/heif-sequence',
]);

export interface PreparedEditorImage {
  src: string;
  fileName: string;
  isGif: boolean;
  wasConvertedFromHeic: boolean;
  originalFile: File;
  ownsBlobUrl: boolean;
}

/**
 * Extracts a user-facing error message from an API/fetch error payload.
 */
export function extractApiErrorMessage(err: unknown, fallback: string): string {
  const fetchErr = err as { data?: { message?: string }; message?: string };
  const apiMessage = fetchErr?.data?.message?.trim();
  return apiMessage || fallback;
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

/**
 * Validates a user-selected image file (up to 25MB raw) and converts HEIC/HEIF
 * images in the browser so every browser can preview and crop them.
 */
export async function prepareImageFileForEditor(file: File): Promise<PreparedEditorImage> {
  if (!import.meta.client) {
    throw new Error('پردازش تصویر فقط در مرورگر امکان‌پذیر است.');
  }

  if (file.size <= 0) {
    throw new Error('فایل انتخاب‌شده خالی است.');
  }

  if (file.size > MAX_RAW_IMAGE_BYTES) {
    throw new Error('حجم فایل خام نباید بیشتر از ۲۵ مگابایت باشد.');
  }

  const mime = file.type.trim().toLowerCase();
  const heicHint = isHeicOrHeifCandidate(file);
  const genericOrEmptyMime = !mime || mime === 'application/octet-stream';

  if (mime && !mime.startsWith('image/') && !heicHint && !genericOrEmptyMime) {
    throw new Error('لطفاً یک فایل تصویری معتبر (JPG، PNG، WebP، GIF یا HEIC) انتخاب کنید.');
  }

  if (heicHint || genericOrEmptyMime) {
    const { isHeic, heicTo } = await import('heic-to/csp');
    const detectedHeic = await isHeic(file).catch(() => false);

    if (detectedHeic || heicHint) {
      try {
        const convertedBlob = await heicTo({
          blob: file,
          type: 'image/jpeg',
          quality: 0.92,
        });
        return {
          src: URL.createObjectURL(convertedBlob),
          fileName: replaceFileExtension(file.name, '.jpg'),
          isGif: false,
          wasConvertedFromHeic: true,
          originalFile: file,
          ownsBlobUrl: true,
        };
      } catch {
        throw new Error('تبدیل تصویر HEIC ناموفق بود. لطفاً تصویر معتبر دیگری انتخاب کنید.');
      }
    }

    const looksLikeStandardImage = await hasStandardBrowserImageSignature(file);
    if (!looksLikeStandardImage) {
      throw new Error('فایل انتخاب‌شده یک تصویر معتبر نیست.');
    }
  }

  return {
    src: URL.createObjectURL(file),
    fileName: file.name || 'image.webp',
    isGif: isGifCandidate(file),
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

function canvasToBlob(canvas: HTMLCanvasElement, type: string, quality: number): Promise<Blob | null> {
  return new Promise((resolve) => {
    canvas.toBlob((blob) => resolve(blob), type, quality);
  });
}

/**
 * Encodes a cropped canvas into a browser-compatible WebP (or JPEG fallback)
 * File guaranteed to be within the server's 10MB limit.
 */
export async function exportCanvasToImageFile(
  canvas: HTMLCanvasElement,
  sourceFileName: string
): Promise<File> {
  const candidates: Array<{ mime: 'image/webp' | 'image/jpeg'; ext: '.webp' | '.jpg' }> = [
    { mime: 'image/webp', ext: '.webp' },
    { mime: 'image/jpeg', ext: '.jpg' },
  ];
  const qualities = [0.9, 0.82, 0.72, 0.6];

  for (const candidate of candidates) {
    for (const quality of qualities) {
      const blob = await canvasToBlob(canvas, candidate.mime, quality);
      if (!blob) continue;

      // Some browsers silently fall back to PNG if WebP encoding is unsupported; skip to JPEG in that case.
      if (candidate.mime === 'image/webp' && blob.type !== 'image/webp') {
        break;
      }

      if (blob.size > 0 && blob.size <= MAX_UPLOAD_IMAGE_BYTES) {
        return new File([blob], replaceFileExtension(sourceFileName, candidate.ext), {
          type: candidate.mime,
        });
      }
    }
  }

  throw new Error('حجم تصویر نهایی پس از برش نباید بیشتر از ۱۰ مگابایت باشد.');
}
