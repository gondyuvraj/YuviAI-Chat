function escapeHtml(text) {
  return String(text || '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

// Lightweight safe Markdown-to-HTML formatter for clean printable PDFs (no raw HTML allowed).
function renderSafeMarkdownForPrint(raw) {
  const escaped = escapeHtml(raw);
  const codeBlocks = [];

  const withPlaceholders = escaped.replace(/```(\w*)\n([\s\S]*?)```/g, (_m, lang, code) => {
    const token = `__CODE_BLOCK_${codeBlocks.length}__`;
    const langLabel = lang ? `<div class="code-lang">${lang}</div>` : '';
    codeBlocks.push(`<div class="code-wrap">${langLabel}<pre><code>${code.trimEnd()}</code></pre></div>`);
    return token;
  });

  const lines = withPlaceholders.split('\n');
  const html = [];
  let inList = false;

  const closeList = () => {
    if (inList) {
      html.push('</ul>');
      inList = false;
    }
  };

  const formatInline = (line) =>
    line
      .replace(/`([^`]+)`/g, '<code class="inline-code">$1</code>')
      .replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>')
      .replace(/\*([^*]+)\*/g, '<em>$1</em>');

  for (const rawLine of lines) {
    const line = rawLine.trim();

    if (/^__CODE_BLOCK_\d+__$/.test(line)) {
      closeList();
      html.push(line);
      continue;
    }

    if (!line) {
      closeList();
      continue;
    }

    if (line.startsWith('### ')) {
      closeList();
      html.push(`<h3>${formatInline(line.slice(4))}</h3>`);
    } else if (line.startsWith('## ')) {
      closeList();
      html.push(`<h2>${formatInline(line.slice(3))}</h2>`);
    } else if (line.startsWith('# ')) {
      closeList();
      html.push(`<h1>${formatInline(line.slice(2))}</h1>`);
    } else if (/^[-*]\s+/.test(line)) {
      if (!inList) {
        html.push('<ul>');
        inList = true;
      }
      html.push(`<li>${formatInline(line.replace(/^[-*]\s+/, ''))}</li>`);
    } else if (/^\d+\.\s+/.test(line)) {
      if (!inList) {
        html.push('<ul>');
        inList = true;
      }
      html.push(`<li>${formatInline(line.replace(/^\d+\.\s+/, ''))}</li>`);
    } else if (line.startsWith('&gt; ')) {
      closeList();
      html.push(`<blockquote>${formatInline(line.slice(5))}</blockquote>`);
    } else if (line === '---') {
      closeList();
      html.push('<hr />');
    } else {
      closeList();
      html.push(`<p>${formatInline(line)}</p>`);
    }
  }

  closeList();

  return html
    .join('\n')
    .replace(/__CODE_BLOCK_(\d+)__/g, (_m, idx) => codeBlocks[Number(idx)] || '');
}

export function buildPrintableChatHtml(conversation, messages) {
  const title = escapeHtml(conversation?.title || 'YuviAI Chat');
  const exportedAt = new Date().toLocaleString();

  const body = messages
    .map((msg) => {
      const isUser = msg.role === 'user';
      const roleLabel = isUser ? 'You' : 'YuviAI';
      const attachmentHtml = msg.attachments?.length
        ? `<div class="attachments">Attachments: ${msg.attachments
            .map((a) => `<span>${escapeHtml(a.originalFileName)}</span>`)
            .join(', ')}</div>`
        : '';

      return `
        <section class="msg ${isUser ? 'msg-user' : 'msg-ai'}">
          <div class="role">${roleLabel}</div>
          ${attachmentHtml}
          <div class="content">${renderSafeMarkdownForPrint(msg.content || '')}</div>
        </section>
      `;
    })
    .join('\n');

  return `<!doctype html>
<html lang="en">
<head>
  <meta charset="UTF-8" />
  <title>${title} - YuviAI Chat</title>
  <style>
    @page { margin: 16mm; }
    * { box-sizing: border-box; }
    body {
      font-family: 'Segoe UI', Inter, Arial, sans-serif;
      color: #1f1b12;
      background: #ffffff;
      margin: 0;
      padding: 0;
      line-height: 1.6;
      font-size: 13.5px;
    }
    .doc-header {
      border-bottom: 2px solid #f59e0b;
      padding-bottom: 12px;
      margin-bottom: 20px;
    }
    .brand {
      font-size: 12px;
      font-weight: 700;
      color: #b45309;
      letter-spacing: 0.05em;
      text-transform: uppercase;
    }
    h1.doc-title {
      margin: 4px 0 4px;
      font-size: 22px;
      color: #1f1b12;
    }
    .meta {
      font-size: 11.5px;
      color: #6b6252;
    }
    .msg {
      margin-bottom: 16px;
      padding: 12px 15px;
      border-radius: 10px;
      border: 1px solid #e8dfc7;
      page-break-inside: avoid;
    }
    .msg-user {
      background: #fef9e7;
      border-color: #f4d67e;
    }
    .msg-ai {
      background: #ffffff;
    }
    .role {
      font-size: 11px;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: #b45309;
      margin-bottom: 6px;
    }
    .attachments {
      font-size: 11.5px;
      color: #5c5240;
      margin-bottom: 6px;
    }
    .attachments span {
      display: inline-block;
      background: #f6efda;
      padding: 2px 6px;
      border-radius: 4px;
      margin-right: 4px;
    }
    .content p { margin: 0 0 8px; }
    .content p:last-child { margin-bottom: 0; }
    .content h1, .content h2, .content h3 {
      margin: 12px 0 6px;
      color: #1f1b12;
    }
    .content ul { margin: 6px 0 10px; padding-left: 20px; }
    .content li { margin: 3px 0; }
    .content strong { color: #92400e; }
    .content blockquote {
      margin: 8px 0;
      padding: 8px 12px;
      border-left: 3px solid #f59e0b;
      background: #fffbeb;
    }
    .inline-code {
      background: #f6efda;
      padding: 1px 5px;
      border-radius: 4px;
      font-family: Consolas, monospace;
      font-size: 12.5px;
    }
    .code-wrap {
      margin: 10px 0;
      border: 1px solid #e2d9c0;
      border-radius: 8px;
      overflow: hidden;
      background: #faf7ef;
    }
    .code-lang {
      font-size: 10.5px;
      font-weight: 600;
      text-transform: uppercase;
      padding: 4px 10px;
      background: #f1e9d2;
      color: #7c5800;
    }
    pre {
      margin: 0;
      padding: 10px 12px;
      overflow-x: auto;
      font-family: Consolas, monospace;
      font-size: 12px;
      line-height: 1.5;
      white-space: pre-wrap;
      word-break: break-word;
    }
  </style>
</head>
<body>
  <div class="doc-header">
    <div class="brand">YuviAI Chat</div>
    <h1 class="doc-title">${title}</h1>
    <div class="meta">Exported on ${escapeHtml(exportedAt)}</div>
  </div>
  ${body}
</body>
</html>`;
}

export function exportConversationAsPdf(conversation, messages) {
  const html = buildPrintableChatHtml(conversation, messages);

  // Print via an isolated iframe so pop-up blockers never interfere
  const iframe = document.createElement('iframe');
  iframe.style.position = 'fixed';
  iframe.style.right = '0';
  iframe.style.bottom = '0';
  iframe.style.width = '0';
  iframe.style.height = '0';
  iframe.style.border = '0';
  iframe.setAttribute('aria-hidden', 'true');
  document.body.appendChild(iframe);

  const doc = iframe.contentDocument || iframe.contentWindow?.document;
  if (!doc) {
    document.body.removeChild(iframe);
    return;
  }

  doc.open();
  doc.write(html);
  doc.close();

  setTimeout(() => {
    iframe.contentWindow?.focus();
    iframe.contentWindow?.print();
    setTimeout(() => {
      if (iframe.parentNode) {
        iframe.parentNode.removeChild(iframe);
      }
    }, 1000);
  }, 250);
}
