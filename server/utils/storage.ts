import type {
  CalendarEvent,
  Contact,
  CreateCalendarEventInput,
  CreateWishlistItemInput,
  NotificationItem,
  ProfileResponse,
  ProfileUser,
  ReservedItem,
  UpdateCalendarEventInput,
  WishlistData,
  WishlistEntry,
} from '~~/shared/types';
import { INITIAL_USERS } from '../data/users';
import { INITIAL_WISHLISTS } from '../data/wishlists';
import { INITIAL_RESERVED_BY_ME } from '../data/reserved';
import { INITIAL_CONTACTS } from '../data/contacts';
import { INITIAL_CALENDAR_EVENTS } from '../data/calendarEvents';
import { INITIAL_NOTIFICATIONS } from '../data/notifications';
import { INITIAL_ABOUT_DATA } from '../data/about';

// In-memory state holding cloned data for runtime simulation
class DataStore {
  private users: ProfileUser[] = structuredClone(INITIAL_USERS);
  private wishlists: Record<string, WishlistData> = structuredClone(INITIAL_WISHLISTS);
  private reservedByMe: ReservedItem[] = structuredClone(INITIAL_RESERVED_BY_ME);
  private contacts: Contact[] = structuredClone(INITIAL_CONTACTS);
  private calendarEvents: CalendarEvent[] = structuredClone(INITIAL_CALENDAR_EVENTS);
  private notifications: NotificationItem[] = structuredClone(INITIAL_NOTIFICATIONS);

  // --- Users & Profile ---
  public getProfile(): ProfileResponse {
    const user = this.getUserById('me') ?? this.users[0];
    if (!user) {
      throw createError({ statusCode: 404, statusMessage: 'پروفایل کاربر یافت نشد' });
    }
    const myWishlist = this.getWishlistByUserId('me');
    const wishlistItems = (myWishlist?.items ?? []).slice(0, 4).map((i) => ({
      id: i.id,
      image: i.image,
      alt: i.title,
    }));

    return {
      user,
      wishlist: wishlistItems,
      wishlistCount: myWishlist?.items.length ?? user.wishlistCount,
      reserved: this.reservedByMe,
      reservedCount: this.reservedByMe.length,
    };
  }

  public getUserById(id: string): ProfileUser | null {
    const user = this.users.find((u) => u.id === id);
    return user ? structuredClone(user) : null;
  }

  public searchUsers(query: string): ProfileUser[] {
    const norm = query.trim().toLowerCase().replace(/^@/, '');
    if (!norm) return [];
    return this.users
      .filter((u) => u.name.toLowerCase().includes(norm) || u.username.toLowerCase().includes(norm))
      .map((u) => structuredClone(u));
  }

  public toggleFollowUser(userId: string): { isFollowing: boolean; followers: number } {
    const target = this.users.find((u) => u.id === userId);
    if (!target) {
      throw createError({ statusCode: 404, statusMessage: 'کاربر مورد نظر یافت نشد' });
    }
    const nextState = !target.isFollowing;
    target.isFollowing = nextState;
    target.followers += nextState ? 1 : -1;
    return { isFollowing: nextState, followers: target.followers };
  }

  // --- Wishlists ---
  public getWishlistByUserId(userId: string): WishlistData | null {
    const data = this.wishlists[userId];
    if (data) {
      return structuredClone(data);
    }
    const user = this.getUserById(userId);
    if (!user) return null;

    // Default wishlist for users that don't have custom ones yet
    const newWishlist: WishlistData = {
      owner: {
        id: user.id,
        name: user.name,
        username: user.username,
        avatar: user.avatar,
      },
      title: `ویش‌لیست ${user.name}`,
      items: [],
    };
    this.wishlists[userId] = newWishlist;
    return structuredClone(newWishlist);
  }

  public getWishlistItem(userId: string, itemId: number): { owner: WishlistData['owner']; item: WishlistEntry } | null {
    const list = this.getWishlistByUserId(userId);
    if (!list) return null;
    const item = list.items.find((i) => i.id === itemId);
    if (!item) return null;
    return { owner: list.owner, item: structuredClone(item) };
  }

  public addWishlistItem(userId: string, input: CreateWishlistItemInput): WishlistEntry {
    const list = this.getWishlistByUserId(userId);
    if (!list) {
      throw createError({ statusCode: 404, statusMessage: 'ویش‌لیست کاربر یافت نشد' });
    }

    const nextId = (this.wishlists[userId]?.items.reduce((max, i) => Math.max(max, i.id), 0) ?? 0) + 1;
    const newItem: WishlistEntry = {
      id: nextId,
      title: input.title,
      price: input.price ?? 0,
      image: input.image || '/images/wishlist-1.jpg',
      shopUrl: input.link,
      brand: input.note,
    };

    if (!this.wishlists[userId]) {
      this.wishlists[userId] = list;
    }
    this.wishlists[userId].items.unshift(newItem);

    // Also update profile user wishlistCount
    const user = this.users.find((u) => u.id === userId);
    if (user) {
      user.wishlistCount = this.wishlists[userId].items.length;
    }

    return structuredClone(newItem);
  }

  public toggleReserveWishlistItem(userId: string, itemId: number): { reservedByMe: boolean; reservedBy?: { id: string; avatar: string }[] } {
    const list = this.wishlists[userId];
    if (!list) {
      throw createError({ statusCode: 404, statusMessage: 'ویش‌لیست یافت نشد' });
    }
    const item = list.items.find((i) => i.id === itemId);
    if (!item) {
      throw createError({ statusCode: 404, statusMessage: 'کادو یافت نشد' });
    }

    const nextState = !item.reservedByMe;
    item.reservedByMe = nextState;
    if (nextState) {
      item.reservedBy = [{ id: 'me', avatar: '/images/avatar-placeholder.jpg' }];
      // Add to reservedByMe
      if (!this.reservedByMe.some((r) => r.id === item.id)) {
        this.reservedByMe.unshift({
          id: item.id,
          image: item.image,
          alt: item.title,
          title: item.title,
          status: 'در حال رزرو',
          reserverAvatar: '/images/avatar-placeholder.jpg',
        });
      }
    } else {
      item.reservedBy = undefined;
      this.reservedByMe = this.reservedByMe.filter((r) => r.id !== item.id);
    }

    return {
      reservedByMe: nextState,
      reservedBy: item.reservedBy,
    };
  }

  public toggleFavoriteWishlistItem(userId: string, itemId: number): { isFavorite: boolean } {
    const list = this.wishlists[userId];
    if (!list) {
      throw createError({ statusCode: 404, statusMessage: 'ویش‌لیست یافت نشد' });
    }
    const item = list.items.find((i) => i.id === itemId);
    if (!item) {
      throw createError({ statusCode: 404, statusMessage: 'کادو یافت نشد' });
    }
    item.isFavorite = !item.isFavorite;
    return { isFavorite: item.isFavorite };
  }

  public getReservedByMe(): ReservedItem[] {
    return structuredClone(this.reservedByMe);
  }

  // --- Contacts ---
  public getContacts(): Contact[] {
    return structuredClone(this.contacts);
  }

  public addContact(userId: string): Contact {
    const existing = this.contacts.find((c) => c.userId === userId);
    if (existing) return structuredClone(existing);

    const user = this.getUserById(userId);
    if (!user) {
      throw createError({ statusCode: 404, statusMessage: 'کاربر مورد نظر یافت نشد' });
    }

    const newContact: Contact = {
      id: `c_${Date.now()}`,
      userId: user.id,
      name: user.name,
      username: user.username,
      avatar: user.avatar,
    };
    this.contacts.unshift(newContact);
    return structuredClone(newContact);
  }

  public updateContact(contactId: string, name: string): Contact {
    const contact = this.contacts.find((c) => c.id === contactId);
    if (!contact) {
      throw createError({ statusCode: 404, statusMessage: 'مخاطب یافت نشد' });
    }
    contact.name = name.trim() || contact.name;
    return structuredClone(contact);
  }

  public deleteContact(contactId: string): boolean {
    const initialLen = this.contacts.length;
    this.contacts = this.contacts.filter((c) => c.id !== contactId);
    return this.contacts.length < initialLen;
  }

  // --- Calendar Events ---
  public getCalendarEvents(): CalendarEvent[] {
    return structuredClone(this.calendarEvents);
  }

  public addCalendarEvent(input: CreateCalendarEventInput): CalendarEvent {
    const newEvent: CalendarEvent = {
      id: `u_${Date.now()}`,
      title: input.title.trim(),
      subtitle: input.subtitle,
      icon: input.icon,
      jy: input.jy,
      jm: input.jm,
      jd: input.jd,
      repeat: input.repeat,
      source: 'user',
    };
    this.calendarEvents.push(newEvent);
    return structuredClone(newEvent);
  }

  public updateCalendarEvent(id: string, input: UpdateCalendarEventInput): CalendarEvent {
    const index = this.calendarEvents.findIndex((e) => e.id === id);
    if (index === -1) {
      throw createError({ statusCode: 404, statusMessage: 'مناسبت یافت نشد' });
    }
    const current = this.calendarEvents[index];
    if (!current) {
      throw createError({ statusCode: 404, statusMessage: 'مناسبت یافت نشد' });
    }

    const updated: CalendarEvent = {
      ...current,
      title: input.title !== undefined ? input.title.trim() : current.title,
      subtitle: input.subtitle !== undefined ? input.subtitle : current.subtitle,
      icon: input.icon !== undefined ? input.icon : current.icon,
      jy: input.jy !== undefined ? input.jy : current.jy,
      jm: input.jm !== undefined ? input.jm : current.jm,
      jd: input.jd !== undefined ? input.jd : current.jd,
      repeat: input.repeat !== undefined ? input.repeat : current.repeat,
      excludedYears: input.excludedYears !== undefined ? input.excludedYears : current.excludedYears,
    };

    this.calendarEvents[index] = updated;
    return structuredClone(updated);
  }

  public deleteCalendarEvent(id: string, year?: number): boolean {
    const event = this.calendarEvents.find((e) => e.id === id);
    if (!event) return false;

    if (year !== undefined && event.repeat === 'yearly') {
      event.excludedYears = [...(event.excludedYears ?? []), year];
      return true;
    }

    this.calendarEvents = this.calendarEvents.filter((e) => e.id !== id);
    return true;
  }

  // --- Notifications ---
  public getNotifications(): NotificationItem[] {
    return structuredClone(this.notifications);
  }

  public markNotificationAsRead(id: string): boolean {
    const item = this.notifications.find((n) => n.id === id);
    if (item) {
      item.isRead = true;
      return true;
    }
    return false;
  }

  public markAllNotificationsAsRead(): void {
    this.notifications.forEach((n) => {
      n.isRead = true;
    });
  }

  public deleteNotification(id: string): boolean {
    const initialLen = this.notifications.length;
    this.notifications = this.notifications.filter((n) => n.id !== id);
    return this.notifications.length < initialLen;
  }

  public clearAllNotifications(): void {
    this.notifications = [];
  }

  // --- About ---
  public getAboutData() {
    return structuredClone(INITIAL_ABOUT_DATA);
  }
}

// Singleton storage instance for the Nitro server
const store = new DataStore();

export function useDataStore(): DataStore {
  return store;
}
