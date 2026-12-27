import { buildMarkdownExport } from '../../utils/exportMarkdown';

describe('exportMarkdown utility', () => {
  it('formats conversation title, roles, and attachments as clean Markdown', () => {
    const md = buildMarkdownExport(
      { title: 'EF Core Tips' },
      [
        {
          role: 'user',
          content: 'Summarize notes',
          attachments: [{ originalFileName: 'notes.txt' }],
        },
        {
          role: 'assistant',
          content: 'Here is your summary.',
          attachments: [],
        },
      ]
    );

    expect(md).toContain('# EF Core Tips');
    expect(md).toContain('## You');
    expect(md).toContain('`notes.txt`');
    expect(md).toContain('## YuviAI');
    expect(md).toContain('Here is your summary.');
  });
});
