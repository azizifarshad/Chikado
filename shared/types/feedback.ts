export interface FeedbackAuthor {
  id: string;
  name: string;
  username: string;
  avatar: string;
}

export interface FeedbackReply {
  id: string;
  message: string;
  admin: FeedbackAuthor | null;
  createdAt: string;
}

export interface FeedbackItem {
  id: string;
  message: string;
  imageUrls: string[];
  author: FeedbackAuthor;
  isMine: boolean;
  createdAt: string;
  updatedAt: string;
  replies: FeedbackReply[];
}

export interface CreateFeedbackPayload {
  message?: string;
  imageUrls?: string[];
}

export interface CreateFeedbackReplyPayload {
  message: string;
}
