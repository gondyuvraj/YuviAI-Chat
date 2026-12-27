import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { vi } from 'vitest';
import { ProjectModal } from '../ProjectModal';
import { PromptLibraryDrawer } from '../PromptLibraryDrawer';
import { AuthProvider } from '../../context/AuthContext';
import { WorkspaceProvider } from '../../context/WorkspaceContext';

vi.mock('../../api/apiClient', () => ({
  setAccessToken: vi.fn(),
  getAccessToken: vi.fn(() => null),
  setOnAuthLost: vi.fn(),
  refreshSession: vi.fn(async () => null),
  apiFetch: vi.fn(),
}));

describe('Workspace developer features', () => {
  it('ProjectModal creates a project with name and instructions', async () => {
    const user = userEvent.setup();
    const onSave = vi.fn();
    const onClose = vi.fn();

    render(<ProjectModal onSave={onSave} onClose={onClose} />);

    await user.type(screen.getByLabelText('Project name'), 'Java OOPs Prep');
    await user.type(screen.getByLabelText(/Project instructions/i), 'Use Java 21 examples.');
    await user.click(screen.getByRole('button', { name: 'Create project' }));

    expect(onSave).toHaveBeenCalledWith(
      expect.objectContaining({
        name: 'Java OOPs Prep',
        instructions: 'Use Java 21 examples.',
      })
    );
    expect(onClose).toHaveBeenCalled();
  });

  it('PromptLibraryDrawer filters prompts and selects a template', async () => {
    const user = userEvent.setup();
    const onSelectPrompt = vi.fn();
    const onClose = vi.fn();

    render(
      <AuthProvider>
        <WorkspaceProvider>
          <PromptLibraryDrawer onSelectPrompt={onSelectPrompt} onClose={onClose} />
        </WorkspaceProvider>
      </AuthProvider>
    );

    await user.type(screen.getByLabelText('Search prompts'), 'Optimize SQL');
    expect(screen.getByText('Optimize SQL Query')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Use prompt' }));
    expect(onSelectPrompt).toHaveBeenCalledWith(expect.stringContaining('SQL query'));
    expect(onClose).toHaveBeenCalled();
  });
});
