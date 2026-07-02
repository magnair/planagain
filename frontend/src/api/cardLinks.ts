import client from './client';
import type { CardLink } from '../types';

export const cardLinksApi = {
  list: (cardId: string) =>
    client.get<CardLink[]>(`/api/cards/${cardId}/links`).then(r => r.data),
  create: (cardId: string, url: string, title?: string) =>
    client.post<CardLink>(`/api/cards/${cardId}/links`, { url, title }).then(r => r.data),
  delete: (id: string) => client.delete(`/api/links/${id}`),
};
