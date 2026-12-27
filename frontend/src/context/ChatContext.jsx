import { createContext, useCallback, useContext, useEffect, useRef, useState } from 'react';
import { apiFetch } from '../api/apiClient';
import { streamSseRequest } from '../api/sseClient';
import { useAuth } from './AuthContext';

const ChatContext = createContext(null);

export function ChatProvider({ children }) {
  const { isAuthenticated } = useAuth();
  const [conversations, setConversations] = useState([]);
  const [searchQuery, setSearchQuery] = useState('');
  const [activeConversationId, setActiveConversationId] = useState(null);
  const [messages, setMessages] = useState([]);
  const [loadingConversations, setLoadingConversations] = useState(false);
  const [loadingMessages, setLoadingMessages] = useState(false);
  const [isStreaming, setIsStreaming] = useState(false);
  const [error, setError] = useState(null);

  const abortControllerRef = useRef(null);

  const loadConversations = useCallback(async (search = '') => {
    if (!isAuthenticated) {
      return;
    }

    setLoadingConversations(true);
    try {
      const params = new URLSearchParams({ page: '1', pageSize: '50' });
      if (search.trim()) {
        params.set('search', search.trim());
      }
      const data = await apiFetch(`/conversations?${params.toString()}`);
      setConversations(data.items || []);
    } catch (err) {
      setError(err.message || 'Could not load conversations.');
    } finally {
      setLoadingConversations(false);
    }
  }, [isAuthenticated]);

  useEffect(() => {
    if (!isAuthenticated) {
      setConversations([]);
      setActiveConversationId(null);
      setMessages([]);
      setError(null);
      return;
    }

    const timer = setTimeout(() => {
      loadConversations(searchQuery);
    }, searchQuery ? 250 : 0);

    return () => clearTimeout(timer);
  }, [isAuthenticated, searchQuery, loadConversations]);

  const selectConversation = useCallback(async (conversationId) => {
    if (!conversationId) {
      setActiveConversationId(null);
      setMessages([]);
      return;
    }

    if (abortControllerRef.current) {
      abortControllerRef.current.abort();
      abortControllerRef.current = null;
      setIsStreaming(false);
    }

    setActiveConversationId(conversationId);
    setLoadingMessages(true);
    setError(null);

    try {
      const data = await apiFetch(`/conversations/${conversationId}/messages`);
      setMessages(data || []);
    } catch (err) {
      setError(err.message || 'Could not load messages.');
      setMessages([]);
    } finally {
      setLoadingMessages(false);
    }
  }, []);

  const createConversation = useCallback(async (title = null) => {
    setError(null);
    const created = await apiFetch('/conversations', {
      method: 'POST',
      body: title ? { title } : {},
    });
    setConversations((prev) => [created, ...prev]);
    setActiveConversationId(created.id);
    setMessages([]);
    return created;
  }, []);

  const startNewChat = useCallback(() => {
    if (abortControllerRef.current) {
      abortControllerRef.current.abort();
      abortControllerRef.current = null;
      setIsStreaming(false);
    }
    setActiveConversationId(null);
    setMessages([]);
    setError(null);
  }, []);

  const renameConversation = useCallback(async (conversationId, title) => {
    const updated = await apiFetch(`/conversations/${conversationId}`, {
      method: 'PATCH',
      body: { title },
    });
    setConversations((prev) =>
      sortConversations(prev.map((c) => (c.id === conversationId ? updated : c)))
    );
    return updated;
  }, []);

  const togglePinConversation = useCallback(async (conversationId, isPinned) => {
    const updated = await apiFetch(`/conversations/${conversationId}`, {
      method: 'PATCH',
      body: { isPinned },
    });
    setConversations((prev) =>
      sortConversations(prev.map((c) => (c.id === conversationId ? updated : c)))
    );
    return updated;
  }, []);

  const deleteConversation = useCallback(async (conversationId) => {
    await apiFetch(`/conversations/${conversationId}`, { method: 'DELETE' });
    setConversations((prev) => prev.filter((c) => c.id !== conversationId));
    if (activeConversationId === conversationId) {
      setActiveConversationId(null);
      setMessages([]);
    }
  }, [activeConversationId]);

  const stopStreaming = useCallback(() => {
    if (abortControllerRef.current) {
      abortControllerRef.current.abort();
      abortControllerRef.current = null;
    }
    setIsStreaming(false);
  }, []);

  const runStream = useCallback(async ({ path, method, body, targetConversationId, tempUserId, tempAssistantId }) => {
    const controller = new AbortController();
    abortControllerRef.current = controller;
    setIsStreaming(true);
    setError(null);

    // Never mutate the ID read inside React state updaters (React 19 batches them asynchronously).
    const placeholderUserId = tempUserId;
    const placeholderAssistantId = tempAssistantId;
    let resolvedAssistantId = null;

    const isTargetAssistant = (msgId) =>
      msgId === placeholderAssistantId || (resolvedAssistantId !== null && msgId === resolvedAssistantId);

    try {
      await streamSseRequest(path, {
        method,
        body,
        signal: controller.signal,
        onEvent: (eventName, payload) => {
          if (eventName === 'meta') {
            const serverUserId = payload.userMessageId;
            const serverAssistantId = payload.assistantMessageId;
            resolvedAssistantId = serverAssistantId;

            setMessages((prev) =>
              prev.map((m) => {
                if (placeholderUserId && serverUserId && m.id === placeholderUserId) {
                  return { ...m, id: serverUserId };
                }
                if (m.id === placeholderAssistantId && serverAssistantId) {
                  return { ...m, id: serverAssistantId, model: payload.model };
                }
                return m;
              })
            );

            if (payload.title) {
              setConversations((prev) =>
                sortConversations(
                  prev.map((c) =>
                    c.id === targetConversationId
                      ? { ...c, title: payload.title, updatedAt: new Date().toISOString() }
                      : c
                  )
                )
              );
            }
          } else if (eventName === 'delta') {
            const chunk = payload.text || '';
            setMessages((prev) =>
              prev.map((m) =>
                isTargetAssistant(m.id)
                  ? { ...m, content: (m.content || '') + chunk }
                  : m
              )
            );
          } else if (eventName === 'done') {
            setMessages((prev) =>
              prev.map((m) =>
                isTargetAssistant(m.id)
                  ? {
                      ...m,
                      status: payload.status || 'completed',
                      tokenCount: payload.tokenCount ?? m.tokenCount,
                      model: payload.model || m.model,
                      isStreaming: false,
                    }
                  : m
              )
            );

            setConversations((prev) =>
              sortConversations(
                prev.map((c) =>
                  c.id === targetConversationId
                    ? {
                        ...c,
                        title: payload.title || c.title,
                        updatedAt: new Date().toISOString(),
                      }
                    : c
                )
              )
            );
          } else if (eventName === 'error') {
            setMessages((prev) =>
              prev.map((m) =>
                isTargetAssistant(m.id)
                  ? {
                      ...m,
                      status: 'error',
                      content: m.content || payload.message || 'Unable to generate a response.',
                      isStreaming: false,
                    }
                  : m
              )
            );
            setError(payload.message || 'Unable to generate a response.');
          }
        },
      });
    } catch (err) {
      if (err.name === 'AbortError') {
        setMessages((prev) =>
          prev.map((m) =>
            isTargetAssistant(m.id) ? { ...m, status: 'stopped', isStreaming: false } : m
          )
        );
      } else {
        setMessages((prev) =>
          prev.map((m) =>
            isTargetAssistant(m.id)
              ? {
                  ...m,
                  status: 'error',
                  content: m.content || err.message || 'Something went wrong.',
                  isStreaming: false,
                }
              : m
          )
        );
        setError(err.message || 'Something went wrong while sending your message.');
      }
    } finally {
      if (abortControllerRef.current === controller) {
        abortControllerRef.current = null;
      }
      setIsStreaming(false);
    }
  }, []);

  const uploadAttachment = useCallback(async (file) => {
    const formData = new FormData();
    formData.append('file', file);
    return apiFetch('/attachments', { method: 'POST', body: formData });
  }, []);

  const submitFeedback = useCallback(async (messageId, isPositive) => {
    const current = messages.find((m) => m.id === messageId);
    const shouldClear = current?.myFeedback === isPositive;

    setMessages((prev) =>
      prev.map((m) =>
        m.id === messageId ? { ...m, myFeedback: shouldClear ? null : isPositive } : m
      )
    );

    try {
      if (shouldClear) {
        await apiFetch(`/messages/${messageId}/feedback`, { method: 'DELETE' });
      } else {
        await apiFetch(`/messages/${messageId}/feedback`, {
          method: 'PUT',
          body: { isPositive },
        });
      }
    } catch (err) {
      // Revert optimistic update on failure
      setMessages((prev) =>
        prev.map((m) =>
          m.id === messageId ? { ...m, myFeedback: current?.myFeedback ?? null } : m
        )
      );
      setError(err.message || 'Could not save feedback.');
    }
  }, [messages]);

  const sendMessage = useCallback(async (content, attachments = []) => {
    const trimmed = content.trim();
    if (!trimmed || isStreaming) {
      return;
    }

    let conversationId = activeConversationId;
    if (!conversationId) {
      const created = await createConversation();
      conversationId = created.id;
    }

    const tempUserId = `temp-user-${Date.now()}`;
    const tempAssistantId = `temp-assistant-${Date.now()}`;
    const nowIso = new Date().toISOString();

    setMessages((prev) => [
      ...prev,
      {
        id: tempUserId,
        conversationId,
        role: 'user',
        content: trimmed,
        status: 'completed',
        attachments,
        createdAt: nowIso,
      },
      {
        id: tempAssistantId,
        conversationId,
        role: 'assistant',
        content: '',
        status: 'completed',
        isStreaming: true,
        myFeedback: null,
        attachments: [],
        createdAt: nowIso,
      },
    ]);

    const attachmentIds = attachments.map((a) => a.id);

    await runStream({
      path: `/conversations/${conversationId}/messages`,
      method: 'POST',
      body: attachmentIds.length > 0 ? { content: trimmed, attachmentIds } : { content: trimmed },
      targetConversationId: conversationId,
      tempUserId,
      tempAssistantId,
    });
  }, [activeConversationId, createConversation, isStreaming, runStream]);

  const regenerateLastReply = useCallback(async () => {
    if (!activeConversationId || isStreaming) {
      return;
    }

    const tempAssistantId = `temp-assistant-${Date.now()}`;
    const lastUserIndex = findLastIndex(messages, (m) => m.role === 'user');
    if (lastUserIndex === -1) {
      return;
    }

    setMessages((prev) => [
      ...prev.slice(0, lastUserIndex + 1),
      {
        id: tempAssistantId,
        conversationId: activeConversationId,
        role: 'assistant',
        content: '',
        status: 'completed',
        isStreaming: true,
        attachments: [],
        createdAt: new Date().toISOString(),
      },
    ]);

    await runStream({
      path: `/conversations/${activeConversationId}/messages/regenerate`,
      method: 'POST',
      targetConversationId: activeConversationId,
      tempAssistantId,
    });
  }, [activeConversationId, isStreaming, messages, runStream]);

  const editLastUserMessage = useCallback(async (messageId, newContent) => {
    const trimmed = newContent.trim();
    if (!activeConversationId || !trimmed || isStreaming) {
      return;
    }

    const tempAssistantId = `temp-assistant-${Date.now()}`;
    const targetIndex = messages.findIndex((m) => m.id === messageId);
    if (targetIndex === -1) {
      return;
    }

    setMessages((prev) => [
      ...prev.slice(0, targetIndex),
      { ...prev[targetIndex], content: trimmed },
      {
        id: tempAssistantId,
        conversationId: activeConversationId,
        role: 'assistant',
        content: '',
        status: 'completed',
        isStreaming: true,
        attachments: [],
        createdAt: new Date().toISOString(),
      },
    ]);

    await runStream({
      path: `/conversations/${activeConversationId}/messages/${messageId}`,
      method: 'PUT',
      body: { content: trimmed },
      targetConversationId: activeConversationId,
      tempAssistantId,
    });
  }, [activeConversationId, isStreaming, messages, runStream]);

  const activeConversation = conversations.find((c) => c.id === activeConversationId) || null;

  return (
    <ChatContext.Provider
      value={{
        conversations,
        activeConversation,
        activeConversationId,
        messages,
        searchQuery,
        setSearchQuery,
        loadingConversations,
        loadingMessages,
        isStreaming,
        error,
        clearError: () => setError(null),
        loadConversations,
        selectConversation,
        startNewChat,
        renameConversation,
        togglePinConversation,
        deleteConversation,
        sendMessage,
        uploadAttachment,
        submitFeedback,
        stopStreaming,
        regenerateLastReply,
        editLastUserMessage,
      }}
    >
      {children}
    </ChatContext.Provider>
  );
}

export function useChat() {
  const ctx = useContext(ChatContext);
  if (!ctx) {
    throw new Error('useChat must be used within ChatProvider');
  }
  return ctx;
}

function sortConversations(list) {
  return [...list].sort((a, b) => {
    if (a.isPinned !== b.isPinned) {
      return a.isPinned ? -1 : 1;
    }
    return new Date(b.updatedAt) - new Date(a.updatedAt);
  });
}

function findLastIndex(arr, predicate) {
  for (let i = arr.length - 1; i >= 0; i -= 1) {
    if (predicate(arr[i])) {
      return i;
    }
  }
  return -1;
}
