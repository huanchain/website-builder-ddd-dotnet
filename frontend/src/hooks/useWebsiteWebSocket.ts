import { useCallback, useEffect, useRef, useState } from 'react';
import { getStoredToken } from '../api/client';
import { BlockNode, ThemeSettings } from '../types/builder';

export interface CollaboratorPresence {
  connectionId: string;
  userId: string;
  displayName: string;
  selectedBlockId?: string | null;
  connectedAtUtc: string;
}

export type WsStatus = 'disconnected' | 'connecting' | 'connected';

interface UseWebsiteWebSocketOptions {
  websiteId: string | null;
  enabled: boolean;
  onRemoteLayoutDraft: (pageId: string, blocks: BlockNode[], actor: string) => void;
  onRemoteThemeDraft: (theme: ThemeSettings, actor: string) => void;
  onServerEvent: (type: string, message: string) => void;
}

export function useWebsiteWebSocket({
  websiteId,
  enabled,
  onRemoteLayoutDraft,
  onRemoteThemeDraft,
  onServerEvent
}: UseWebsiteWebSocketOptions) {
  const [status, setStatus] = useState<WsStatus>('disconnected');
  const [collaborators, setCollaborators] = useState<CollaboratorPresence[]>([]);
  const [connectionId, setConnectionId] = useState<string | null>(null);

  const socketRef = useRef<WebSocket | null>(null);
  const reconnectTimerRef = useRef<number | null>(null);
  const pingTimerRef = useRef<number | null>(null);
  const callbacksRef = useRef({ onRemoteLayoutDraft, onRemoteThemeDraft, onServerEvent });
  callbacksRef.current = { onRemoteLayoutDraft, onRemoteThemeDraft, onServerEvent };

  useEffect(() => {
    if (!enabled || !websiteId) {
      setStatus('disconnected');
      setCollaborators([]);
      return;
    }

    const token = getStoredToken();
    if (!token) {
      setStatus('disconnected');
      return;
    }

    let disposed = false;

    const connect = () => {
      if (disposed) return;
      setStatus('connecting');

      const protocol = window.location.protocol === 'https:' ? 'wss:' : 'ws:';
      const url = `${protocol}//${window.location.host}/ws/websites/${websiteId}?access_token=${encodeURIComponent(token)}`;
      const ws = new WebSocket(url);
      socketRef.current = ws;

      ws.onopen = () => {
        if (disposed) return;
        setStatus('connected');
        pingTimerRef.current = window.setInterval(() => {
          if (ws.readyState === WebSocket.OPEN) {
            ws.send(JSON.stringify({ type: 'ping' }));
          }
        }, 25000);
      };

      ws.onmessage = (event) => {
        try {
          const msg = JSON.parse(event.data);
          switch (msg.type) {
            case 'connected':
              setConnectionId(msg.connectionId ?? null);
              if (Array.isArray(msg.collaborators)) {
                setCollaborators(msg.collaborators);
              }
              break;
            case 'presence.updated':
              if (Array.isArray(msg.collaborators)) {
                setCollaborators(msg.collaborators);
              }
              break;
            case 'layout.draft':
              if (msg.pageId && Array.isArray(msg.blocks)) {
                callbacksRef.current.onRemoteLayoutDraft(msg.pageId, msg.blocks, msg.actor || 'Collaborator');
              }
              break;
            case 'theme.draft':
              if (msg.theme) {
                callbacksRef.current.onRemoteThemeDraft(msg.theme, msg.actor || 'Collaborator');
              }
              break;
            case 'website.published':
              callbacksRef.current.onServerEvent(
                msg.type,
                `Live update: ${msg.actor || 'Team'} published v${msg.payload?.version ?? ''}`
              );
              break;
            case 'layout.saved':
              callbacksRef.current.onServerEvent(
                msg.type,
                `Synced: ${msg.actor || 'Team'} saved page layout`
              );
              break;
          }
        } catch {
          // ignore non-JSON frame
        }
      };

      ws.onclose = () => {
        if (pingTimerRef.current) {
          clearInterval(pingTimerRef.current);
          pingTimerRef.current = null;
        }
        if (disposed) return;
        setStatus('disconnected');
        reconnectTimerRef.current = window.setTimeout(connect, 3000);
      };

      ws.onerror = () => {
        ws.close();
      };
    };

    connect();

    return () => {
      disposed = true;
      if (reconnectTimerRef.current) clearTimeout(reconnectTimerRef.current);
      if (pingTimerRef.current) clearInterval(pingTimerRef.current);
      socketRef.current?.close();
      socketRef.current = null;
    };
  }, [websiteId, enabled]);

  const send = useCallback((payload: object) => {
    const ws = socketRef.current;
    if (ws && ws.readyState === WebSocket.OPEN) {
      ws.send(JSON.stringify(payload));
    }
  }, []);

  const sendCursorSelect = useCallback(
    (blockId: string | null) => send({ type: 'cursor.select', blockId }),
    [send]
  );

  const sendLayoutDraft = useCallback(
    (pageId: string, blocks: BlockNode[]) => send({ type: 'layout.draft', pageId, blocks }),
    [send]
  );

  const sendThemeDraft = useCallback(
    (theme: ThemeSettings) => send({ type: 'theme.draft', theme }),
    [send]
  );

  return {
    status,
    connectionId,
    collaborators,
    sendCursorSelect,
    sendLayoutDraft,
    sendThemeDraft
  };
}
