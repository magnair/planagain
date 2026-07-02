import client from './client';
import type { Card, CardPriority, Label } from '../types';

export const cardsApi = {
  list: (columnId: string) =>
    client.get<Card[]>(`/api/columns/${columnId}/cards`).then(r => r.data),
  create: (columnId: string, data: { title: string; description?: string; dueDate?: string; priority: CardPriority; swimlaneId?: string }) =>
    client.post<Card>(`/api/columns/${columnId}/cards`, data).then(r => r.data),
  update: (id: string, data: { title: string; description?: string; dueDate?: string; priority: CardPriority }) =>
    client.put<Card>(`/api/cards/${id}`, data).then(r => r.data),
  delete: (id: string) => client.delete(`/api/cards/${id}`),
  move: (id: string, targetColumnId: string, targetOrder: number, targetSwimlaneId?: string) =>
    client.post<Card>(`/api/cards/${id}/move`, { targetColumnId, targetOrder, targetSwimlaneId }).then(r => r.data),
  createLabel: (boardId: string, name: string, color: string) =>
    client.post<Label>(`/api/boards/${boardId}/labels`, { name, color }).then(r => r.data),
  addLabel: (cardId: string, labelId: string) =>
    client.post(`/api/cards/${cardId}/labels/${labelId}`),
  removeLabel: (cardId: string, labelId: string) =>
    client.delete(`/api/cards/${cardId}/labels/${labelId}`),
  addAssignee: (cardId: string, userId: string) =>
    client.post(`/api/cards/${cardId}/assignees/${userId}`),
  removeAssignee: (cardId: string, userId: string) =>
    client.delete(`/api/cards/${cardId}/assignees/${userId}`),
};
