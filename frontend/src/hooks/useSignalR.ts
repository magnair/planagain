import { HubConnection, HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { useEffect, useRef } from 'react';
import { useAuth } from '../contexts/AuthContext';

type EventHandlers = Record<string, (...args: unknown[]) => void>;

export function useSignalR(boardId: string | undefined, handlers: EventHandlers) {
  const { token } = useAuth();
  const connectionRef = useRef<HubConnection | null>(null);

  useEffect(() => {
    if (!boardId || !token) return;

    const hubUrl = import.meta.env.VITE_SIGNALR_HUB_URL;
    const connection = new HubConnectionBuilder()
      .withUrl(`${hubUrl}?access_token=${token}`)
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    Object.entries(handlers).forEach(([event, handler]) => {
      connection.on(event, handler);
    });

    connection.start()
      .then(() => connection.invoke('JoinBoard', boardId))
      .catch(console.error);

    connectionRef.current = connection;

    return () => {
      connection.invoke('LeaveBoard', boardId)
        .catch(console.error)
        .finally(() => connection.stop());
    };
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [boardId, token]);

  return connectionRef;
}
