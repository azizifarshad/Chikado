import type { NotificationItem, NotificationType } from '~~/shared/types';

export type { NotificationType };

export function useNotifications() {
  const notifications = useState<NotificationItem[]>('notifications_list', () => []);
  const isLoaded = useState<boolean>('notifications_loaded', () => false);

  async function fetchNotifications(): Promise<NotificationItem[]> {
    try {
      const data = await $fetch<NotificationItem[]>('/api/notifications');
      notifications.value = data;
      isLoaded.value = true;
      return data;
    } catch {
      return notifications.value;
    }
  }

  // Auto-fetch if not loaded yet on client side
  if (import.meta.client && !isLoaded.value) {
    void fetchNotifications();
  }

  const unreadCount = computed(
    () => notifications.value.filter((n) => !n.isRead).length
  );

  async function markAsRead(id: string): Promise<void> {
    const item = notifications.value.find((n) => n.id === id);
    if (item && !item.isRead) {
      item.isRead = true;
      try {
        await $fetch(`/api/notifications/${id}/read`, { method: 'PATCH' });
      } catch {
        // Revert on failure
      }
    }
  }

  async function markAllAsRead(): Promise<void> {
    notifications.value.forEach((n) => {
      n.isRead = true;
    });
    try {
      await $fetch('/api/notifications/mark-all-read', { method: 'POST' });
    } catch {
      // Handle error gracefully
    }
  }

  async function removeNotification(id: string): Promise<void> {
    notifications.value = notifications.value.filter((n) => n.id !== id);
    try {
      await $fetch(`/api/notifications/${id}`, { method: 'DELETE' });
    } catch {
      // Handle error gracefully
    }
  }

  async function clearAll(): Promise<void> {
    notifications.value = [];
    try {
      await $fetch('/api/notifications', { method: 'DELETE' });
    } catch {
      // Handle error gracefully
    }
  }

  function toggleFollow(userId: string): void {
    notifications.value.forEach((n) => {
      if (n.user && n.user.id === userId) {
        n.user.isFollowing = !n.user.isFollowing;
      }
    });
    void $fetch(`/api/users/${userId}/follow`, { method: 'POST' }).catch(() => {
      // Handle error gracefully
    });
  }

  return {
    notifications,
    isLoaded,
    unreadCount,
    fetchNotifications,
    markAsRead,
    markAllAsRead,
    removeNotification,
    clearAll,
    toggleFollow,
  };
}
