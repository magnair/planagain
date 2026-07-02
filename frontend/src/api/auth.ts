import client from './client';
import type { User } from '../types';

export const authApi = {
  me: () => client.get<User>('/api/auth/me').then(r => r.data),
  loginUrl: () => `${import.meta.env.VITE_API_BASE_URL}/api/auth/google/login`,
  logout: () => client.post('/api/auth/logout'),
};
