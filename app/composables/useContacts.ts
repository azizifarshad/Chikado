import type { Contact, ProfileUser } from '~~/shared/types';

export function useContacts() {
  const config = useRuntimeConfig();
  const apiBase = config.public.apiBase;

  const contacts = useState<Contact[]>('contacts_list', () => []);
  const isLoaded = useState<boolean>('contacts_loaded', () => false);

  async function fetchContacts(): Promise<Contact[]> {
    try {
      const data = await $fetch<Contact[]>(`${apiBase}/api/v1/contacts`, {
        credentials: 'include',
      });
      contacts.value = data;
      isLoaded.value = true;
      return data;
    } catch {
      return contacts.value;
    }
  }

  const isContact = (userId: string): boolean =>
    contacts.value.some((c) => c.userId === userId);

  async function addContact(u: ProfileUser): Promise<void> {
    if (isContact(u.id)) return;
    try {
      const created = await $fetch<Contact>(`${apiBase}/api/v1/contacts`, {
        method: 'POST',
        body: { userId: u.id },
        credentials: 'include',
      });
      contacts.value.unshift(created);
    } catch {
      // Handle error gracefully
    }
  }

  async function updateContact(id: string, patch: { name: string }): Promise<void> {
    try {
      const updated = await $fetch<Contact>(`${apiBase}/api/v1/contacts/${id}`, {
        method: 'PATCH',
        body: patch,
        credentials: 'include',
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
      await $fetch(`${apiBase}/api/v1/contacts/${id}`, {
        method: 'DELETE',
        credentials: 'include',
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
    addContact,
    updateContact,
    removeContact,
  };
}
