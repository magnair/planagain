import client from './client';
import type { Board, BoardInvite, BoardRole } from '../types';

export const invitesApi = {
  create: (boardId: string, role: Exclude<BoardRole, 'Owner'>) =>
    client.post<BoardInvite>(`/api/boards/${boardId}/invites`, { role }).then(r => r.data),
  list: (boardId: string) =>
    client.get<BoardInvite[]>(`/api/boards/${boardId}/invites`).then(r => r.data),
  revoke: (boardId: string, inviteId: string) =>
    client.delete(`/api/boards/${boardId}/invites/${inviteId}`),
  redeem: (code: string) =>
    client.post<Board>('/api/invites/redeem', { code }).then(r => r.data),
};
