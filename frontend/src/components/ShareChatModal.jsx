import { useMemo, useState } from 'react';
import { Check, Copy, FileText, Link2, MessageCircle, Share2, X } from 'lucide-react';
import {
  buildMarkdownShare,
  buildPlainTextShare,
  buildShareLink,
} from '../utils/shareChat';
import styles from './ShareChatModal.module.css';

export function ShareChatModal({ conversation, messages, onClose }) {
  const [copiedKey, setCopiedKey] = useState('');

  const { url: shareUrl, tooLarge } = useMemo(
    () => buildShareLink(conversation, messages),
    [conversation, messages]
  );

  const plainText = useMemo(
    () => buildPlainTextShare(conversation, messages),
    [conversation, messages]
  );

  const markdownText = useMemo(
    () => buildMarkdownShare(conversation, messages),
    [conversation, messages]
  );

  const copyValue = async (key, value) => {
    try {
      await navigator.clipboard.writeText(value);
      setCopiedKey(key);
      setTimeout(() => setCopiedKey(''), 2000);
    } catch {
      // Clipboard API may be unavailable
    }
  };

  const handleNativeShare = async () => {
    if (navigator.share) {
      try {
        await navigator.share({
          title: conversation?.title || 'YuviAI Chat',
          text: shareUrl ? `${conversation?.title || 'YuviAI Chat'}\n${shareUrl}` : plainText,
        });
      } catch {
        // User cancelled share dialog
      }
    }
  };

  const whatsappUrl = `https://wa.me/?text=${encodeURIComponent(
    shareUrl
      ? `${conversation?.title || 'YuviAI Chat'}\n${shareUrl}`
      : plainText.slice(0, 1500)
  )}`;

  return (
    <div
      className={styles.backdrop}
      onClick={(e) => {
        if (e.target === e.currentTarget) onClose();
      }}
      role="dialog"
      aria-modal="true"
      aria-labelledby="share-modal-title"
    >
      <div className={styles.modal}>
        <div className={styles.header}>
          <div className={styles.titleRow}>
            <Share2 size={19} color="var(--accent)" aria-hidden="true" />
            <h2 id="share-modal-title" className={styles.title}>Share chat</h2>
          </div>
          <button
            type="button"
            className={styles.closeBtn}
            onClick={onClose}
            aria-label="Close share dialog"
          >
            <X size={18} />
          </button>
        </div>

        <p className={styles.warning}>
          Anyone with the link can view a read-only snapshot of this conversation. Please avoid sharing passwords or private secrets.
        </p>

        {tooLarge ? (
          <p className={styles.tooLarge}>
            This chat is too long for a single URL link. Use <strong>Copy text</strong> or <strong>Copy Markdown</strong> below instead.
          </p>
        ) : (
          <div className={styles.linkBox}>
            <input
              type="text"
              readOnly
              value={shareUrl || ''}
              className={styles.linkInput}
              aria-label="Shareable chat link"
              onFocus={(e) => e.target.select()}
            />
            <button
              type="button"
              className={styles.primaryBtn}
              onClick={() => copyValue('link', shareUrl)}
            >
              {copiedKey === 'link' ? <Check size={15} /> : <Link2 size={15} />}
              <span>{copiedKey === 'link' ? 'Copied' : 'Copy link'}</span>
            </button>
          </div>
        )}

        <div className={styles.actionGrid}>
          <button
            type="button"
            className={styles.actionCard}
            onClick={() => copyValue('text', plainText)}
          >
            {copiedKey === 'text' ? <Check size={16} className={styles.doneText} /> : <Copy size={16} />}
            <span>{copiedKey === 'text' ? 'Copied text' : 'Copy text'}</span>
          </button>

          <button
            type="button"
            className={styles.actionCard}
            onClick={() => copyValue('md', markdownText)}
          >
            {copiedKey === 'md' ? <Check size={16} className={styles.doneText} /> : <FileText size={16} />}
            <span>{copiedKey === 'md' ? 'Copied .md' : 'Copy Markdown'}</span>
          </button>

          <a
            href={whatsappUrl}
            target="_blank"
            rel="noopener noreferrer"
            className={styles.actionCard}
          >
            <MessageCircle size={16} color="var(--accent)" />
            <span>WhatsApp</span>
          </a>

          {typeof navigator !== 'undefined' && typeof navigator.share === 'function' ? (
            <button type="button" className={styles.actionCard} onClick={handleNativeShare}>
              <Share2 size={16} color="var(--accent)" />
              <span>More apps</span>
            </button>
          ) : (
            <button
              type="button"
              className={styles.actionCard}
              onClick={() => copyValue('link2', shareUrl || plainText)}
            >
              {copiedKey === 'link2' ? <Check size={16} className={styles.doneText} /> : <Share2 size={16} />}
              <span>{copiedKey === 'link2' ? 'Copied!' : 'Copy for sharing'}</span>
            </button>
          )}
        </div>
      </div>
    </div>
  );
}
