import { buildPrintableChatHtml } from '../../utils/exportPdf';

describe('exportPdf utility', () => {
  it('escapes raw HTML/scripts and formats Markdown cleanly for PDF print', () => {
    const html = buildPrintableChatHtml(
      { title: 'Java OOPs <script>alert(1)</script>' },
      [
        { role: 'user', content: 'Explain **OOP**', attachments: [{ originalFileName: 'notes.pdf' }] },
        { role: 'assistant', content: '## Pillars\n- **Encapsulation**\n```java\nclass Car {}\n```' },
      ]
    );

    expect(html).not.toContain('<script>alert(1)</script>');
    expect(html).toContain('&lt;script&gt;alert(1)&lt;/script&gt;');
    expect(html).toContain('<strong>Encapsulation</strong>');
    expect(html).toContain('class="code-lang">java');
    expect(html).toContain('notes.pdf');
    expect(html).toContain('YuviAI Chat');
  });
});
