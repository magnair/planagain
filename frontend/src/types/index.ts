export interface User {
  id: string;
  email: string;
  name: string;
  avatarUrl?: string;
}

export type BoardRole = 'Owner' | 'Editor' | 'Viewer';

export interface Board {
  id: string;
  name: string;
  description?: string;
  owner: User;
  userRole: BoardRole;
  createdAt: string;
  memberCount: number;
}

export interface BoardMember {
  userId: string;
  name: string;
  email: string;
  avatarUrl?: string;
  role: BoardRole;
}

export interface BoardInvite {
  id: string;
  code: string;
  role: Exclude<BoardRole, 'Owner'>;
  createdAt: string;
}

export type CardPriority = 'Low' | 'Medium' | 'High' | 'Critical';

export interface Column {
  id: string;
  boardId: string;
  name: string;
  order: number;
}

export interface Label {
  id: string;
  name: string;
  color: string;
}

export interface Card {
  id: string;
  columnId: string;
  swimlaneId?: string;
  title: string;
  description?: string;
  dueDate?: string;
  priority: CardPriority;
  order: number;
  assignees: User[];
  labels: Label[];
  checklistTotal: number;
  checklistCompleted: number;
  linksCount: number;
  createdAt: string;
  updatedAt: string;
}

export interface Swimlane {
  id: string;
  boardId: string;
  name: string;
  order: number;
}

export interface ChecklistItem {
  id: string;
  title: string;
  isCompleted: boolean;
  order: number;
}

export interface CardLink {
  id: string;
  url: string;
  title?: string;
}
