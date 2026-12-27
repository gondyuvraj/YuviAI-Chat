import { buildPlainTextShare, buildShareLink, parseShareHash } from '../../utils/shareChat';

describe('shareChat helpers', () => {
  it('round-trips a shared chat link cleanly (including Unicode/Marathi text)', () => {
    const conv = { title: 'Java OOPs मराठी Notes' };
    const msgs = [
      { role: 'user', content: 'Explain polymorphism' },
      { role: 'assistant', content: 'Polymorphism means many forms.' },
    ];

    const { url, tooLarge } = buildShareLink(conv, msgs);
    expect(tooLarge).toBe(false);
    expect(url).toContain('/shared#');

    const hash = url.slice(url.indexOf('#'));
    const parsed = parseShareHash(hash);
    expect(parsed.title).toBe('Java OOPs मराठी Notes');
    expect(parsed.messages).toHaveLength(2);
    expect(parsed.messages[0].role).toBe('user');
    expect(parsed.messages[1].content).toBe('Polymorphism means many forms.');
  });

  it('formats plain text share cleanly', () => {
    const text = buildPlainTextShare({ title: 'Demo' }, [
      { role: 'user', content: 'Hi' },
      { role: 'assistant', content: 'Hello!' },
    ]);
    expect(text).toContain('You:\nHi');
    expect(text).toContain('YuviAI:\nHello!');
  });
});
