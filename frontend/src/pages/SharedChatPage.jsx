import { useMemo } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { BrandLogo } from '../components/BrandLogo';
import { MarkdownRenderer } from '../components/MarkdownRenderer';
import { parseShareHash } from '../utils/shareChat';
import styles from './SharedChatPage.module.css';

export function SharedChatPage() {
  const location = useLocation();
  const shared = useMemo(() => parseShareHash(location.hash), [location.hash]);

  return (
    <div className={styles.page}>
      <header className={styles.header}>
        <Link to="/" className={styles.brand}>
          <BrandLogo size={26} />
          <span>YuviAI Chat</span>
        </Link>
        <Link to="/" className={styles.cta}>Start your own chat</Link>
      </header>

      <main className={styles.container}>
        {!shared ? (
          <div className={styles.empty}>
            <h2>Invalid or empty share link</h2>
            <p>Ask the sender to copy the link again, or start a new conversation on YuviAI Chat.</p>
          </div>
        ) : (
          <>
            <div className={styles.titleBlock}>
              <h1 className={styles.title}>{shared.title}</h1>
              <span className={styles.meta}>
                Read-only shared snapshot
                {shared.sharedAt ? ` · ${new Date(shared.sharedAt).toLocaleString()}` : ''}
              </span>
            </div>

            <div className={styles.list}>
              {shared.messages.map((msg) =>
                msg.role === 'user' ? (
                  <div key={msg.id} className={styles.userRow}>
                    <div className={styles.userBubble}>{msg.content}</div>
                  </div>
                ) : (
                  <div key={msg.id} className={styles.assistantRow}>
                    <BrandLogo size={26} />
                    <div className={styles.assistantBody}>
                      <MarkdownRenderer content={msg.content} />
                    </div>
                  </div>
                )
              )}
            </div>
          </>
        )}
      </main>
    </div>
  );
}
