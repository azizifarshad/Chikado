export interface Contact {
  id: string;
  userId: string;
  name: string;
  username: string;
  avatar: string;
}

export interface CreateContactInput {
  userId: string;
}

export interface UpdateContactInput {
  name: string;
}
