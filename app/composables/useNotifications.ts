import type { NotificationItem, NotificationType } from '~~/shared/types';

export type { NotificationType };

export function useNotifications() {
  const auth = useAuth();
  const notifications = useState<NotificationItem[]>('notifications_list', () => []);
  const isLoaded = useState<boolean>('notifications_loaded', () => false);
  const isFetching = useState<boolean>('notifications_fetching', () => false);

  async function fetchNotifications(): Promise<NotificationItem[]> {
    if (!auth.isAuthenticated.value) {
      notifications.value = [];
      isLoaded.value = false;
      return [];
    }
    if (isFetching.value) {
      return notifications.value;
    }
    isFetching.value = true;
    try {
      const data = await $fetch<NotificationItem[]>('/api/v1/notifications', {
        credentials: 'include',
      });
      notifications.value = data;
      isLoaded.value = true;
      return data;
    } catch {
      return notifications.value;
    } finally {
      isFetching.value = false;
    }
  }

  if (import.meta.client && !isLoaded.value && !isFetching.value && auth.isAuthenticated.value) {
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
        await $fetch(`/api/v1/notifications/${id}/read`, {
          method: 'PATCH',
          credentials: 'include',
        });
      } catch {
        item.isRead = false;
      }
    }
  }

  async function markAllAsRead(): Promise<void> {
    notifications.value.forEach((n) => {
      n.isRead = true;
    });
    try {
      await $fetch('/api/v1/notifications/mark-all-read', {
        method: 'POST',
        credentials: 'include',
      });
    } catch {
      // Handle error gracefully
    }
  }

  async function removeNotification(id: string): Promise<void> {
    const prev = [...notifications.value];
    notifications.value = notifications.value.filter((n) => n.id !== id);
    try {
      await $fetch(`/api/v1/notifications/${id}`, {
        method: 'DELETE',
        credentials: 'include',
      });
    } catch {
      notifications.value = prev;
    }
  }

  async function clearAll(): Promise<void> {
    const prev = [...notifications.value];
    notifications.value = [];
    try {
      await $fetch('/api/v1/notifications', {
        method: 'DELETE',
        credentials: 'include',
      });
    } catch {
      notifications.value = prev;
    }
  }

  function toggleFollow(userId: string): void {
    notifications.value.forEach((n) => {
      if (n.user && n.user.id === userId) {
        n.user.isFollowing = !n.user.isFollowing;
      }
    });
    void $fetch(`/api/v1/users/${userId}/follow`, {
      method: 'POST',
      credentials: 'include',
    }).catch(() => {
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
