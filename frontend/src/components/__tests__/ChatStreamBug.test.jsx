import { act, render, screen } from '@testing-library/react';
import { vi } from 'vitest';
import { AuthProvider } from '../../context/AuthContext';
import { ChatProvider, useChat } from '../../context/ChatContext';

vi.mock('../../api/apiClient', () => ({
  setAccessToken: vi.fn(),
  getAccessToken: vi.fn(() => 'fake-token'),
  setOnAuthLost: vi.fn(),
  refreshSession: vi.fn(async () => ({
    accessToken: 'fake-token',
    user: { id: 'u1', email: 'test@yuviai.local', displayName: 'Test', roles: ['User'] },
  })),
  apiFetch: vi.fn(async (path, opts) => {
    if (path.startsWith('/conversations') && opts?.method === 'POST') {
      return { id: 'conv-1', title: 'New Chat', isPinned: false, messageCount: 0, updatedAt: new Date().toISOString() };
    }
    return { items: [], page: 1, pageSize: 50, totalCount: 0 };
  }),
}));

vi.mock('../../api/sseClient', () => ({
  streamSseRequest: vi.fn(async (_path, { onEvent }) => {
    // Emit meta, deltas, and done synchronously to catch React 19 batching closure bugs
    onEvent('meta', {
      conversationId: 'conv-1',
      userMessageId: 'srv-user-1',
      assistantMessageId: 'srv-asst-1',
      model: 'mock-yuviai-1',
      title: 'Test Title',
    });
    onEvent('delta', { text: 'Hello ' });
    onEvent('delta', { text: 'from server!' });
    onEvent('done', { messageId: 'srv-asst-1', status: 'completed', tokenCount: 5, model: 'mock-yuviai-1' });
  }),
}));

function Harness() {
  const { messages, sendMessage } = useChat();
  return (
    <div>
      <button type="button" onClick={() => sendMessage('Hi')}>Send</button>
      {messages.map((m) => (
        <div key={m.id} data-testid={`msg-${m.role}`} data-id={m.id} data-streaming={String(Boolean(m.isStreaming))}>
          {m.content}
        </div>
      ))}
    </div>
  );
}

describe('ChatContext SSE batching regression', () => {
  it('applies meta, deltas, and done cleanly even when fired in the same tick', async () => {
    render(
      <AuthProvider>
        <ChatProvider>
          <Harness />
        </ChatProvider>
      </AuthProvider>
    );

    const btn = await screen.findByRole('button', { name: 'Send' });
    await act(async () => {
      btn.click();
    });

    const assistantMsg = await screen.findByTestId('msg-assistant');
    expect(assistantMsg).toHaveTextContent('Hello from server!');
    expect(assistantMsg).toHaveAttribute('data-id', 'srv-asst-1');
    expect(assistantMsg).toHaveAttribute('data-streaming', 'false');

    const userMsg = screen.getByTestId('msg-user');
    expect(userMsg).toHaveAttribute('data-id', 'srv-user-1');
  });
});
