import { buildMarkdownExport } from './exportMarkdown';

const MAX_HASH_LENGTH = 12000;

export function buildPlainTextShare(conversation, messages) {
  const title = conversation?.title || 'YuviAI Chat';
  const lines = [title, '='.repeat(Math.min(title.length, 40)), ''];

  for (const msg of messages) {
    const label = msg.role === 'user' ? 'You' : 'YuviAI';
    lines.push(`${label}:`);
    lines.push(msg.content || '');
    lines.push('');
  }

  lines.push('— Shared from YuviAI Chat');
  return lines.join('\n').trim();
}

export function buildMarkdownShare(conversation, messages) {
  return buildMarkdownExport(conversation, messages);
}

function toBase64Url(str) {
  const bytes = new TextEncoder().encode(str);
  let binary = '';
  for (let i = 0; i < bytes.length; i += 1) {
    binary += String.fromCharCode(bytes[i]);
  }
  return btoa(binary).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

function fromBase64Url(encoded) {
  const base64 = encoded.replace(/-/g, '+').replace(/_/g, '/');
  const padded = base64 + '='.repeat((4 - (base64.length % 4)) % 4);
  const binary = atob(padded);
  const bytes = new Uint8Array(binary.length);
  for (let i = 0; i < binary.length; i += 1) {
    bytes[i] = binary.charCodeAt(i);
  }
  return new TextDecoder().decode(bytes);
}

export function buildShareLink(conversation, messages) {
  const snapshot = {
    t: conversation?.title || 'YuviAI Chat',
    d: new Date().toISOString(),
    m: messages.map((m) => ({
      r: m.role === 'user' ? 'u' : 'a',
      c: m.content || '',
    })),
  };

  const encoded = toBase64Url(JSON.stringify(snapshot));
  if (encoded.length > MAX_HASH_LENGTH) {
    return { url: null, tooLarge: true };
  }

  const origin = typeof window !== 'undefined' ? window.location.origin : 'http://localhost:5173';
  return { url: `${origin}/shared#${encoded}`, tooLarge: false };
}

export function parseShareHash(hash) {
  try {
    const raw = (hash || '').replace(/^#/, '').trim();
    if (!raw) return null;
    const data = JSON.parse(fromBase64Url(raw));
    if (!Array.isArray(data?.m)) return null;

    return {
      title: typeof data.t === 'string' ? data.t : 'Shared Chat',
      sharedAt: data.d || null,
      messages: data.m
        .filter((item) => item && typeof item.c === 'string')
        .map((item, idx) => ({
          id: `shared-${idx}`,
          role: item.r === 'u' ? 'user' : 'assistant',
          content: item.c,
        })),
    };
  } catch {
    return null;
  }
}
