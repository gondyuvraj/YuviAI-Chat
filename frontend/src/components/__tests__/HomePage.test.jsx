import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { vi } from 'vitest';
import { AuthProvider } from '../../context/AuthContext';
import { ThemeProvider } from '../../context/ThemeContext';
import { WorkspaceProvider } from '../../context/WorkspaceContext';
import { HomePage } from '../../pages/HomePage';

vi.mock('../../api/sseClient', () => ({
  streamSseRequest: vi.fn(async (_path, { onEvent }) => {
    onEvent('meta', { guest: true, model: 'mock-yuviai-1' });
    onEvent('delta', { text: 'Hello from Guest AI!' });
    onEvent('done', { status: 'completed' });
  }),
}));

describe('HomePage guest chat', () => {
  it('streams a reply right on the home page without redirecting to login', async () => {
    const user = userEvent.setup();

    render(
      <ThemeProvider>
        <AuthProvider>
          <WorkspaceProvider>
            <MemoryRouter>
              <HomePage />
            </MemoryRouter>
          </WorkspaceProvider>
        </AuthProvider>
      </ThemeProvider>
    );

    expect(screen.getByText('Services inside YuviAI Chat')).toBeInTheDocument();

    const input = screen.getByLabelText('Try a prompt');
    await user.type(input, 'Teach me Clean Architecture');
    await user.click(screen.getByLabelText('Send guest prompt'));

    expect(await screen.findByText('Guest Mode')).toBeInTheDocument();
    expect(await screen.findByText('Hello from Guest AI!')).toBeInTheDocument();
    expect(screen.getByText('Teach me Clean Architecture')).toBeInTheDocument();
  });
});
