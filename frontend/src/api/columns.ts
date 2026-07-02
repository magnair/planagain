import client from './client';
import type { Column } from '../types';

export const columnsApi = {
  list: (boardId: string) =>
    client.get<Column[]>(`/api/boards/${boardId}/columns`).then(r => r.data),
  create: (boardId: string, name: string) =>
    client.post<Column>(`/api/boards/${boardId}/columns`, { name }).then(r => r.data),
  update: (id: string, name: string) =>
    client.put<Column>(`/api/columns/${id}`, { name }).then(r => r.data),
  delete: (id: string) => client.delete(`/api/columns/${id}`),
  reorder: (boardId: string, columnIds: string[]) =>
    client.put(`/api/boards/${boardId}/columns/reorder`, { columnIds }),
};
