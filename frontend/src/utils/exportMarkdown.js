export function buildMarkdownExport(conversation, messages) {
  const title = conversation?.title || 'YuviAI Chat';
  const exportedAt = new Date().toISOString();

  const lines = [
    `# ${title}`,
    '',
    `> Exported from YuviAI Chat on ${exportedAt}`,
    '',
    '---',
    '',
  ];

  for (const msg of messages) {
    const roleLabel = msg.role === 'user' ? 'You' : 'YuviAI';
    lines.push(`## ${roleLabel}`);
    lines.push('');

    if (msg.attachments?.length > 0) {
      const names = msg.attachments.map((a) => `\`${a.originalFileName}\``).join(', ');
      lines.push(`*Attachments:* ${names}`);
      lines.push('');
    }

    lines.push(msg.content || '');
    lines.push('');
    lines.push('---');
    lines.push('');
  }

  return lines.join('\n');
}

export function downloadConversationAsMarkdown(conversation, messages) {
  const markdown = buildMarkdownExport(conversation, messages);
  const blob = new Blob([markdown], { type: 'text/markdown;charset=utf-8' });
  const url = URL.createObjectURL(blob);

  const slug = (conversation?.title || 'yuviai-chat')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-|-$/g, '')
    .slice(0, 50) || 'yuviai-chat';

  const link = document.createElement('a');
  link.href = url;
  link.download = `${slug}.md`;
  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);
  URL.revokeObjectURL(url);
}
