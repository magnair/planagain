import client from './client';
import type { Board, BoardMember } from '../types';

export const boardsApi = {
  list: () => client.get<Board[]>('/api/boards').then(r => r.data),
  get: (id: string) => client.get<Board>(`/api/boards/${id}`).then(r => r.data),
  create: (data: { name: string; description?: string }) =>
    client.post<Board>('/api/boards', data).then(r => r.data),
  update: (id: string, data: { name: string; description?: string }) =>
    client.put<Board>(`/api/boards/${id}`, data).then(r => r.data),
  delete: (id: string) => client.delete(`/api/boards/${id}`),
  getMembers: (id: string) =>
    client.get<BoardMember[]>(`/api/boards/${id}/members`).then(r => r.data),
  addMember: (id: string, email: string, role: string) =>
    client.post<BoardMember>(`/api/boards/${id}/members`, { email, role }).then(r => r.data),
  updateMemberRole: (boardId: string, memberId: string, role: string) =>
    client.put(`/api/boards/${boardId}/members/${memberId}`, { role }),
  removeMember: (boardId: string, memberId: string) =>
    client.delete(`/api/boards/${boardId}/members/${memberId}`),
};
