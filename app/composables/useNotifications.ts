import { extractApiErrorMessage } from '~/utils/imageEditor';
import type { FollowRelationStatus, NotificationItem, NotificationType } from '~~/shared/types';
import type { FollowActionResult, FollowMutationResult } from './useUsers';

export type { NotificationType };

export function useNotifications() {
  const auth = useAuth();
  const notifications = useState<NotificationItem[]>('notifications_list', () => []);
  const isLoaded = useState<boolean>('notifications_loaded', () => false);
  const isFetching = useState<boolean>('notifications_fetching', () => false);
  const lastFetchedAt = useState<number>('notifications_last_fetched', () => 0);

  async function fetchNotifications(force = false): Promise<NotificationItem[]> {
    if (!auth.isAuthenticated.value) {
      notifications.value = [];
      isLoaded.value = false;
      return [];
    }
    if (isFetching.value) {
      return notifications.value;
    }
    if (!force && isLoaded.value && Date.now() - lastFetchedAt.value < 5000) {
      return notifications.value;
    }

    isFetching.value = true;
    try {
      const data = await apiFetch<NotificationItem[]>('/api/v1/notifications');
      notifications.value = data;
      isLoaded.value = true;
      lastFetchedAt.value = Date.now();
      return data;
    } catch {
      return notifications.value;
    } finally {
      isFetching.value = false;
    }
  }

  if (import.meta.client) {
    if (!isLoaded.value && !isFetching.value && auth.isAuthenticated.value) {
      void fetchNotifications();
    }

    const listenerBound = useState<boolean>('notifications_focus_bound', () => false);
    if (!listenerBound.value) {
      listenerBound.value = true;
      document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'visible' && auth.isAuthenticated.value) {
          void fetchNotifications(true);
        }
      });
    }
  }

  const unreadCount = computed(
    () => notifications.value.filter((n) => !n.isRead).length
  );

  const pendingFollowRequestCount = computed(
    () =>
      notifications.value.filter(
        (n) => n.type === 'follow' && n.user?.incomingFollowStatus === 'pending'
      ).length
  );

  async function markAsRead(id: string): Promise<void> {
    const item = notifications.value.find((n) => n.id === id);
    if (item && !item.isRead) {
      item.isRead = true;
      try {
        await apiFetch(`/api/v1/notifications/${id}/read`, {
          method: 'PATCH',
        });
      } catch {
        item.isRead = false;
      }
    }
  }

  async function muteReminder(id: string): Promise<boolean> {
    const target = notifications.value.find((n) => n.id === id);
    if (!target) return false;

    const groupKey = target.reminderGroupKey;
    const prevStates = notifications.value.map((n) => ({
      id: n.id,
      isRead: n.isRead,
      isReminderMuted: n.isReminderMuted,
    }));

    notifications.value.forEach((n) => {
      if (n.id === id || (groupKey && n.reminderGroupKey === groupKey)) {
        n.isRead = true;
        n.isReminderMuted = true;
      }
    });

    try {
      await apiFetch(`/api/v1/notifications/${id}/mute-reminder`, {
        method: 'POST',
      });
      return true;
    } catch {
      notifications.value.forEach((n) => {
        const prev = prevStates.find((p) => p.id === n.id);
        if (prev) {
          n.isRead = prev.isRead;
          n.isReminderMuted = prev.isReminderMuted;
        }
      });
      return false;
    }
  }

  async function markAllAsRead(): Promise<void> {
    notifications.value.forEach((n) => {
      n.isRead = true;
    });
    try {
      await apiFetch('/api/v1/notifications/mark-all-read', {
        method: 'POST',
      });
    } catch {
      // Handle error gracefully
    }
  }

  async function removeNotification(id: string): Promise<void> {
    const prev = [...notifications.value];
    notifications.value = notifications.value.filter((n) => n.id !== id);
    try {
      await apiFetch(`/api/v1/notifications/${id}`, {
        method: 'DELETE',
      });
    } catch {
      notifications.value = prev;
    }
  }

  async function clearAll(): Promise<void> {
    const prev = [...notifications.value];
    notifications.value = [];
    try {
      await apiFetch('/api/v1/notifications', {
        method: 'DELETE',
      });
    } catch {
      notifications.value = prev;
    }
  }

  async function toggleFollow(userId: string): Promise<FollowMutationResult | null> {
    const existing = notifications.value.find((n) => n.user?.id === userId)?.user;
    const prevStatus: FollowRelationStatus =
      existing?.followStatus ?? (existing?.isFollowing ? 'accepted' : 'none');
    const prevIsFollowing = existing?.isFollowing ?? false;
    const nextFollow = prevStatus === 'none';
    const optimisticStatus: FollowRelationStatus = nextFollow ? 'pending' : 'none';

    notifications.value.forEach((n) => {
      if (n.user && n.user.id === userId) {
        n.user.followStatus = optimisticStatus;
        n.user.isFollowing = false;
      }
    });

    try {
      const res = await apiFetch<FollowMutationResult>(`/api/v1/users/${userId}/follow`, {
        method: 'POST',
        body: { follow: nextFollow },
      });
      notifications.value.forEach((n) => {
        if (n.user && n.user.id === userId) {
          n.user.followStatus = res.followStatus;
          n.user.isFollowing = res.isFollowing;
          n.user.incomingFollowStatus = res.incomingFollowStatus;
        }
      });
      useContacts().applyFollowUpdate(userId, {
        followStatus: res.followStatus,
        incomingFollowStatus: res.incomingFollowStatus,
        isFollowing: res.isFollowing,
        isMutualFollow: res.isMutualFollow,
      });
      return res;
    } catch {
      notifications.value.forEach((n) => {
        if (n.user && n.user.id === userId) {
          n.user.followStatus = prevStatus;
          n.user.isFollowing = prevIsFollowing;
        }
      });
      return null;
    }
  }

  async function respondToFollowRequest(
    followerId: string,
    accept: boolean
  ): Promise<FollowActionResult | null> {
    const snapshot = notifications.value.map((n) => ({
      ...n,
      user: n.user ? { ...n.user } : undefined,
    }));

    if (accept) {
      notifications.value.forEach((n) => {
        if (n.type === 'follow' && n.user?.id === followerId) {
          n.isRead = true;
          n.user.incomingFollowStatus = 'accepted';
          n.title = 'درخواست دنبال کردن تایید شد ✓';
          n.message = `${n.user.name} اکنون شما را دنبال می‌کند.`;
        }
      });
    } else {
      notifications.value = notifications.value.filter(
        (n) => !(n.type === 'follow' && n.user?.id === followerId && n.user?.incomingFollowStatus === 'pending')
      );
    }

    try {
      const action = accept ? 'accept' : 'reject';
      const res = await apiFetch<FollowActionResult>(
        `/api/v1/profile/follow-requests/${followerId}/${action}`,
        {
          method: 'POST',
        }
      );
      useContacts().applyFollowUpdate(followerId, {
        followStatus: res.followStatus,
        incomingFollowStatus: res.incomingFollowStatus,
        isFollowing: res.isFollowing,
        isMutualFollow: res.isMutualFollow,
      });
      return res;
    } catch {
      notifications.value = snapshot;
      return null;
    }
  }

  async function respondToReservationFollowUp(
    id: string,
    answer: 'yes' | 'no'
  ): Promise<{ ok: boolean; message?: string; notification?: NotificationItem }> {
    try {
      const res = await apiFetch<{
        success: boolean;
        message: string;
        notification?: NotificationItem;
      }>(`/api/v1/notifications/${id}/reservation-response`, {
        method: 'POST',
        body: { answer },
      });

      if (res.notification) {
        const idx = notifications.value.findIndex((n) => n.id === id);
        if (idx !== -1) {
          notifications.value[idx] = res.notification;
        }
      } else {
        const item = notifications.value.find((n) => n.id === id);
        if (item) {
          item.actionResponse = answer;
          item.isRead = true;
        }
      }

      return { ok: true, message: res.message, notification: res.notification };
    } catch (err: unknown) {
      return {
        ok: false,
        message: extractApiErrorMessage(err, 'ثبت پاسخ انجام نشد'),
      };
    }
  }

  return {
    notifications,
    isLoaded,
    unreadCount,
    pendingFollowRequestCount,
    fetchNotifications,
    markAsRead,
    muteReminder,
    markAllAsRead,
    removeNotification,
    clearAll,
    toggleFollow,
    respondToFollowRequest,
    respondToReservationFollowUp,
  };
}
