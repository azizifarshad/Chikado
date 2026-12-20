import type {
  CreateFeedbackPayload,
  CreateFeedbackReplyPayload,
  FeedbackItem,
} from '~~/shared/types';
import { IMAGE_UPLOAD_TIMEOUT_MS, prepareDirectImageUploadFile } from '~/utils/imageEditor';

export function useFeedback(options?: { adminScope?: boolean }) {
  const isAdminScope = Boolean(options?.adminScope);
  const basePath = isAdminScope ? '/api/v1/admin/feedback' : '/api/v1/feedback';

  async function getFeedbacks(): Promise<FeedbackItem[]> {
    return await apiFetch<FeedbackItem[]>(basePath);
  }

  async function uploadFeedbackImage(file: File): Promise<string> {
    const uploadReadyFile = await prepareDirectImageUploadFile(file);
    const form = new FormData();
    form.append('file', uploadReadyFile);

    const res = await apiFetch<{ url: string }>('/api/v1/feedback/upload-image', {
      method: 'POST',
      body: form,
      timeout: IMAGE_UPLOAD_TIMEOUT_MS,
    });
    return res.url;
  }

  async function createFeedback(payload: CreateFeedbackPayload): Promise<FeedbackItem> {
    return await apiFetch<FeedbackItem>('/api/v1/feedback', {
      method: 'POST',
      body: payload,
    });
  }

  async function replyToFeedback(
    feedbackId: string,
    payload: CreateFeedbackReplyPayload,
  ): Promise<FeedbackItem> {
    return await apiFetch<FeedbackItem>(`${basePath}/${feedbackId}/replies`, {
      method: 'POST',
      body: payload,
    });
  }

  async function deleteFeedback(feedbackId: string): Promise<{ success: boolean; message: string }> {
    return await apiFetch<{ success: boolean; message: string }>(`${basePath}/${feedbackId}`, {
      method: 'DELETE',
    });
  }

  return {
    getFeedbacks,
    uploadFeedbackImage,
    createFeedback,
    replyToFeedback,
    deleteFeedback,
  };
}
