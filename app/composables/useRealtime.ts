import type { FollowRelationStatus } from '~~/shared/types';
import { playNotificationChime } from '~/utils/notificationSound';

export interface RealtimeEventPayload {
  type: string;
  actorUserId?: string;
  actorName?: string;
  followStatus?: FollowRelationStatus;
  incomingFollowStatus?: FollowRelationStatus;
  isFollowing?: boolean;
  isMutualFollow?: boolean;
  message?: string;
  occurredAt?: string;
}

const RECONNECT_DELAYS_MS = [2000, 4000, 8000, 15000, 30000];
const REALTIME_EVENT_TYPES = [
  'follow.requested',
  'follow.canceled',
  'follow.accepted',
  'follow.rejected',
  'follow.removed',
  'notifications.updated',
] as const;

let activeEventSource: EventSource | null = null;
let reconnectTimer: ReturnType<typeof setTimeout> | null = null;
let reconnectAttempt = 0;

export function useRealtime() {
  const auth = useAuth();
  const notifications = useNotifications();
  const contacts = useContacts();
  const notify = useNotify();

  const lastFollowEvent = useState<RealtimeEventPayload | null>(
    'realtime_last_follow_event',
    () => null
  );
  const followEventSeq = useState<number>('realtime_follow_seq', () => 0);

  function clearReconnectTimer() {
    if (reconnectTimer !== null) {
      clearTimeout(reconnectTimer);
      reconnectTimer = null;
    }
  }

  function disconnect() {
    clearReconnectTimer();
    reconnectAttempt = 0;
    if (activeEventSource) {
      activeEventSource.close();
      activeEventSource = null;
    }
  }

  function handleIncomingEvent(raw: MessageEvent) {
    let payload: RealtimeEventPayload;
    try {
      payload = JSON.parse(String(raw.data)) as RealtimeEventPayload;
    } catch {
      return;
    }

    lastFollowEvent.value = payload;
    followEventSeq.value += 1;

    void notifications.fetchNotifications(true);

    if (payload.actorUserId) {
      const patch: {
        followStatus?: FollowRelationStatus;
        incomingFollowStatus?: FollowRelationStatus;
        isFollowing?: boolean;
        isMutualFollow?: boolean;
      } = {};
      if (payload.followStatus) patch.followStatus = payload.followStatus;
      if (payload.incomingFollowStatus) {
        patch.incomingFollowStatus = payload.incomingFollowStatus;
      }
      if (typeof payload.isFollowing === 'boolean') {
        patch.isFollowing = payload.isFollowing;
      }
      if (typeof payload.isMutualFollow === 'boolean') {
        patch.isMutualFollow = payload.isMutualFollow;
      }
      if (Object.keys(patch).length > 0) {
        contacts.applyFollowUpdate(payload.actorUserId, patch);
      }
    }

    if (payload.type === 'follow.requested') {
      playNotificationChime();
      notify.info(
        payload.message ||
          `${payload.actorName || 'یک کاربر'} درخواست دنبال کردن برای شما ارسال کرد.`
      );
    } else if (payload.type === 'follow.accepted') {
      playNotificationChime();
      notify.success(
        payload.message ||
          `${payload.actorName || 'کاربر'} درخواست دنبال کردن شما را پذیرفت.`
      );
    } else if (payload.type === 'notifications.updated' && payload.message) {
      playNotificationChime();
      notify.info(payload.message);
    }
  }

  function scheduleReconnect() {
    if (!import.meta.client || !auth.isAuthenticated.value || reconnectTimer !== null) {
      return;
    }

    const delay =
      RECONNECT_DELAYS_MS[Math.min(reconnectAttempt, RECONNECT_DELAYS_MS.length - 1)]!;
    reconnectAttempt += 1;

    reconnectTimer = setTimeout(async () => {
      reconnectTimer = null;
      if (!auth.isAuthenticated.value) return;
      // Ensure access token is refreshed if it expired while disconnected.
      await auth.fetchMe();
      if (auth.isAuthenticated.value) {
        connect();
      }
    }, delay);
  }

  function connect() {
    if (!import.meta.client || !auth.isAuthenticated.value) return;
    if (
      activeEventSource &&
      activeEventSource.readyState !== EventSource.CLOSED
    ) {
      return;
    }

    clearReconnectTimer();

    const source = new EventSource('/api/v1/realtime/events', {
      withCredentials: true,
    });
    activeEventSource = source;

    source.addEventListener('connected', () => {
      reconnectAttempt = 0;
    });

    for (const eventType of REALTIME_EVENT_TYPES) {
      source.addEventListener(eventType, (ev) => {
        handleIncomingEvent(ev as MessageEvent);
      });
    }

    source.onerror = () => {
      if (activeEventSource === source) {
        source.close();
        activeEventSource = null;
      }
      scheduleReconnect();
    };
  }

  return {
    lastFollowEvent,
    followEventSeq,
    connect,
    disconnect,
  };
}
