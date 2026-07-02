import { createContext, useContext, useEffect, useState, type ReactNode } from 'react';
import { authApi } from '../api/auth';
import type { User } from '../types';

interface AuthContextValue {
  user: User | null;
  token: string | null;
  isLoading: boolean;
  login: () => void;
  logout: () => void;
  setToken: (token: string) => void;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null);
  const [token, setTokenState] = useState<string | null>(localStorage.getItem('token'));
  const [isLoading, setIsLoading] = useState(() => !!localStorage.getItem('token'));

  useEffect(() => {
    if (!token) return;
    authApi.me()
      .then(setUser)
      .catch(() => { localStorage.removeItem('token'); setTokenState(null); })
      .finally(() => setIsLoading(false));
  }, [token]);

  const setToken = (t: string) => {
    localStorage.setItem('token', t);
    setIsLoading(true);
    setTokenState(t);
  };

  const login = () => { window.location.href = authApi.loginUrl(); };

  const logout = () => {
    authApi.logout().finally(() => {
      localStorage.removeItem('token');
      setTokenState(null);
      setUser(null);
    });
  };

  return (
    <AuthContext.Provider value={{ user, token, isLoading, login, logout, setToken }}>
      {children}
    </AuthContext.Provider>
  );
}

// eslint-disable-next-line react-refresh/only-export-components
export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used within AuthProvider');
  return ctx;
}
