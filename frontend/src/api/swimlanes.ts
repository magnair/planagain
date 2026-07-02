import client from './client';
import type { Swimlane } from '../types';

export const swimlanesApi = {
  list: (boardId: string) =>
    client.get<Swimlane[]>(`/api/boards/${boardId}/swimlanes`).then(r => r.data),
  create: (boardId: string, name: string) =>
    client.post<Swimlane>(`/api/boards/${boardId}/swimlanes`, { name }).then(r => r.data),
  update: (id: string, name: string) =>
    client.put<Swimlane>(`/api/swimlanes/${id}`, { name }).then(r => r.data),
  delete: (id: string) => client.delete(`/api/swimlanes/${id}`),
  reorder: (boardId: string, swimlaneIds: string[]) =>
    client.put(`/api/boards/${boardId}/swimlanes/reorder`, { swimlaneIds }),
};
