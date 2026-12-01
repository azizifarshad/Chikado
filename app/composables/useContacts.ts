import type { Contact, FollowRelationStatus, ProfileUser } from '~~/shared/types';

export function useContacts() {
  const contacts = useState<Contact[]>('contacts_list', () => []);
  const isLoaded = useState<boolean>('contacts_loaded', () => false);

  async function fetchContacts(): Promise<Contact[]> {
    try {
      const data = await apiFetch<Contact[]>('/api/v1/contacts');
      contacts.value = data;
      isLoaded.value = true;
      return data;
    } catch {
      return contacts.value;
    }
  }

  const isContact = (userId: string): boolean =>
    contacts.value.some((c) => c.userId === userId);

  function applyFollowUpdate(
    userId: string,
    patch: {
      isFollowing?: boolean;
      isMutualFollow?: boolean;
      followStatus?: FollowRelationStatus;
      incomingFollowStatus?: FollowRelationStatus;
    }
  ) {
    const idx = contacts.value.findIndex((c) => c.userId === userId);
    if (idx === -1) return;
    contacts.value[idx] = {
      ...contacts.value[idx]!,
      ...patch,
    };
  }

  async function addContact(u: ProfileUser): Promise<Contact | null> {
    const existing = contacts.value.find((c) => c.userId === u.id);
    if (existing) return existing;
    try {
      const created = await apiFetch<Contact>('/api/v1/contacts', {
        method: 'POST',
        body: { userId: u.id },
      });
      if (!contacts.value.some((c) => c.userId === created.userId)) {
        contacts.value.unshift(created);
      }
      isLoaded.value = true;
      return created;
    } catch {
      return null;
    }
  }

  async function updateContact(id: string, patch: { name: string }): Promise<void> {
    try {
      const updated = await apiFetch<Contact>(`/api/v1/contacts/${id}`, {
        method: 'PATCH',
        body: patch,
      });
      const index = contacts.value.findIndex((c) => c.id === id);
      if (index !== -1) {
        contacts.value[index] = updated;
      }
    } catch {
      // Handle error gracefully
    }
  }

  async function removeContact(id: string): Promise<void> {
    try {
      await apiFetch(`/api/v1/contacts/${id}`, {
        method: 'DELETE',
      });
      contacts.value = contacts.value.filter((c) => c.id !== id);
    } catch {
      // Handle error gracefully
    }
  }

  return {
    contacts,
    isLoaded,
    fetchContacts,
    isContact,
    applyFollowUpdate,
    addContact,
    updateContact,
    removeContact,
  };
}
