import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { vi } from 'vitest';
import { Composer } from '../Composer';
import { MarkdownRenderer } from '../MarkdownRenderer';
import { WelcomeScreen } from '../WelcomeScreen';
import { ThemeProvider } from '../../context/ThemeContext';

describe('Core UI components', () => {
  it('MarkdownRenderer renders formatting and strips raw HTML/script tags', () => {
    const unsafe = `
# Hello YuviAI

<script>window.__xss = true;</script>
<img src="x" onerror="alert(1)" />

\`\`\`js
const x = 42;
\`\`\`
`;
    const { container } = render(
      <ThemeProvider>
        <MarkdownRenderer content={unsafe} />
      </ThemeProvider>
    );

    expect(screen.getByRole('heading', { name: 'Hello YuviAI' })).toBeInTheDocument();
    expect(container.querySelector('script')).toBeNull();
    expect(container.querySelector('img[onerror]')).toBeNull();
    expect(window.__xss).toBeUndefined();
    expect(screen.getByRole('button', { name: 'Copy code' })).toBeInTheDocument();
  });

  it('WelcomeScreen greets user and triggers prompt on card click', async () => {
    const user = userEvent.setup();
    const onSelectPrompt = vi.fn();

    render(<WelcomeScreen userName="Yuvi Patel" onSelectPrompt={onSelectPrompt} />);
    expect(screen.getByText(/Hey Yuvi/i)).toBeInTheDocument();

    await user.click(screen.getByText('Write a C# example'));
    expect(onSelectPrompt).toHaveBeenCalledTimes(1);
    expect(onSelectPrompt.mock.calls[0][0]).toContain('ASP.NET Core');
  });

  it('Composer sends on Enter, allows Shift+Enter newline, and toggles Stop button when streaming', async () => {
    const user = userEvent.setup();
    const onSend = vi.fn();
    const onStop = vi.fn();

    const { rerender } = render(
      <Composer onSend={onSend} onStop={onStop} isStreaming={false} />
    );

    const input = screen.getByLabelText('Message input');
    await user.type(input, 'Hello{Shift>}{Enter}{/Shift}World');
    expect(onSend).not.toHaveBeenCalled();

    await user.keyboard('{Enter}');
    expect(onSend).toHaveBeenCalledWith('Hello\nWorld', []);

    rerender(<Composer onSend={onSend} onStop={onStop} isStreaming />);
    const stopBtn = screen.getByLabelText('Stop generating');
    await user.click(stopBtn);
    expect(onStop).toHaveBeenCalledTimes(1);
  });

  it('Composer + menu exposes image, PDF, code upload, and reply style modes', async () => {
    const user = userEvent.setup();
    const onSend = vi.fn();

    render(
      <Composer
        onSend={onSend}
        onStop={vi.fn()}
        onUploadFile={vi.fn()}
        isStreaming={false}
      />
    );

    await user.click(screen.getByLabelText('Add files or tools'));
    expect(screen.getByText('Upload image')).toBeInTheDocument();
    expect(screen.getByText('Upload PDF document')).toBeInTheDocument();
    expect(screen.getByText('Upload text, CSV, or code')).toBeInTheDocument();

    await user.click(screen.getByText('Explain simply'));
    const input = screen.getByLabelText('Message input');
    await user.type(input, 'Dependency injection{Enter}');

    expect(onSend).toHaveBeenCalledWith(
      'Explain this in very simple terms: Dependency injection',
      []
    );
  });
});
