import client from './client';
import type { ChecklistItem } from '../types';

export const checklistApi = {
  list: (cardId: string) =>
    client.get<ChecklistItem[]>(`/api/cards/${cardId}/checklist`).then(r => r.data),
  create: (cardId: string, title: string) =>
    client.post<ChecklistItem>(`/api/cards/${cardId}/checklist`, { title }).then(r => r.data),
  update: (id: string, title: string, isCompleted: boolean) =>
    client.put<ChecklistItem>(`/api/checklist/${id}`, { title, isCompleted }).then(r => r.data),
  delete: (id: string) => client.delete(`/api/checklist/${id}`),
};
