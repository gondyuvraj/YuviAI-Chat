import { useEffect, useState } from 'react';
import {
  Check,
  Copy,
  FileCode,
  FileText,
  Image as ImageIcon,
  Pencil,
  RotateCcw,
  ThumbsDown,
  ThumbsUp,
  Volume2,
  VolumeX,
} from 'lucide-react';
import { formatFileSize } from '../utils/formatFileSize';
import { BrandLogo } from './BrandLogo';
import { MarkdownRenderer } from './MarkdownRenderer';
import styles from './MessageItem.module.css';

export function MessageItem({
  message,
  isLastUserMessage,
  isLastAssistantMessage,
  isStreaming,
  onRegenerate,
  onEditLastUserMessage,
  onFeedback,
}) {
  const [copied, setCopied] = useState(false);
  const [isSpeaking, setIsSpeaking] = useState(false);
  const [isEditing, setIsEditing] = useState(false);
  const [draft, setDraft] = useState(message.content || '');

  const canSpeak = typeof window !== 'undefined' && 'speechSynthesis' in window;

  useEffect(() => () => {
    if (isSpeaking && canSpeak) {
      window.speechSynthesis.cancel();
    }
  }, [isSpeaking, canSpeak]);

  const handleToggleSpeak = () => {
    if (!canSpeak) return;
    if (isSpeaking) {
      window.speechSynthesis.cancel();
      setIsSpeaking(false);
      return;
    }

    window.speechSynthesis.cancel();
    const utterance = new SpeechSynthesisUtterance(message.content || '');
    utterance.onend = () => setIsSpeaking(false);
    utterance.onerror = () => setIsSpeaking(false);
    setIsSpeaking(true);
    window.speechSynthesis.speak(utterance);
  };

  const renderAttachmentIcon = (kind) => {
    if (kind === 'image') return <ImageIcon size={13} aria-hidden="true" />;
    if (kind === 'pdf') return <FileText size={13} aria-hidden="true" />;
    return <FileCode size={13} aria-hidden="true" />;
  };

  const handleCopy = async () => {
    try {
      await navigator.clipboard.writeText(message.content || '');
      setCopied(true);
      setTimeout(() => setCopied(false), 1800);
    } catch {
      // Clipboard API unavailable
    }
  };

  const handleSaveEdit = async () => {
    const trimmed = draft.trim();
    if (!trimmed) return;
    setIsEditing(false);
    await onEditLastUserMessage(message.id, trimmed);
  };

  if (message.role === 'user') {
    return (
      <div className={`${styles.row} ${styles.userRow}`}>
        <div className={styles.userWrap}>
          {isEditing ? (
            <div className={styles.editBox}>
              <textarea
                value={draft}
                onChange={(e) => setDraft(e.target.value)}
                className={styles.editTextarea}
                aria-label="Edit message"
                autoFocus
                onKeyDown={(e) => {
                  if (e.key === 'Enter' && !e.shiftKey) {
                    e.preventDefault();
                    handleSaveEdit();
                  }
                  if (e.key === 'Escape') {
                    setIsEditing(false);
                    setDraft(message.content || '');
                  }
                }}
              />
              <div className={styles.editActions}>
                <button
                  type="button"
                  className={styles.cancelBtn}
                  onClick={() => {
                    setIsEditing(false);
                    setDraft(message.content || '');
                  }}
                >
                  Cancel
                </button>
                <button type="button" className={styles.saveBtn} onClick={handleSaveEdit}>
                  Save &amp; resend
                </button>
              </div>
            </div>
          ) : (
            <>
              {message.attachments?.length > 0 && (
                <div className={styles.attachmentRow}>
                  {message.attachments.map((att) => (
                    <span key={att.id} className={styles.attachmentChip}>
                      {renderAttachmentIcon(att.kind)}
                      <span>{att.originalFileName}</span>
                      {att.sizeBytes > 0 && (
                        <span style={{ color: 'var(--text-muted)', fontSize: '11px' }}>
                          {formatFileSize(att.sizeBytes)}
                        </span>
                      )}
                    </span>
                  ))}
                </div>
              )}
              <div className={styles.userBubble}>{message.content}</div>
              {isLastUserMessage && !isStreaming && (
                <div className={styles.actionBar}>
                  <button
                    type="button"
                    className={styles.actionBtn}
                    onClick={() => {
                      setDraft(message.content || '');
                      setIsEditing(true);
                    }}
                    aria-label="Edit last message"
                  >
                    <Pencil size={13} />
                    <span>Edit</span>
                  </button>
                </div>
              )}
            </>
          )}
        </div>
      </div>
    );
  }

  const showTypingDots = message.isStreaming && !message.content;

  return (
    <div className={styles.row}>
      <div className={styles.avatar}>
        <BrandLogo size={26} />
      </div>

      <div className={styles.contentWrap}>
        <div className={styles.assistantBody}>
          {showTypingDots ? (
            <div className={styles.typingDots} aria-label="YuviAI is thinking">
              <span className={styles.dot} />
              <span className={styles.dot} />
              <span className={styles.dot} />
            </div>
          ) : (
            <>
              <MarkdownRenderer content={message.content} />
              {message.isStreaming && <span className={styles.cursor} aria-hidden="true" />}
            </>
          )}
        </div>

        {!message.isStreaming && message.status === 'stopped' && (
          <span className={`${styles.statusBadge} ${styles.stoppedBadge}`}>Generation stopped</span>
        )}
        {!message.isStreaming && message.status === 'error' && (
          <span className={`${styles.statusBadge} ${styles.errorBadge}`}>Response failed</span>
        )}

        {!message.isStreaming && message.content && (
          <div className={styles.actionBar}>
            <button
              type="button"
              className={styles.actionBtn}
              onClick={handleCopy}
              aria-label="Copy response"
            >
              {copied ? <Check size={13} /> : <Copy size={13} />}
              <span>{copied ? 'Copied' : 'Copy'}</span>
            </button>

            {canSpeak && (
              <button
                type="button"
                className={styles.actionBtn}
                onClick={handleToggleSpeak}
                aria-label={isSpeaking ? 'Stop reading aloud' : 'Read aloud'}
                title={isSpeaking ? 'Stop reading' : 'Read aloud'}
              >
                {isSpeaking ? <VolumeX size={13} /> : <Volume2 size={13} />}
                <span>{isSpeaking ? 'Stop' : 'Listen'}</span>
              </button>
            )}

            {onFeedback && (
              <>
                <button
                  type="button"
                  className={`${styles.actionBtn} ${message.myFeedback === true ? styles.activePositive : ''}`}
                  onClick={() => onFeedback(message.id, true)}
                  aria-label="Like response"
                  title="Good response"
                >
                  <ThumbsUp size={13} />
                </button>
                <button
                  type="button"
                  className={`${styles.actionBtn} ${message.myFeedback === false ? styles.activeNegative : ''}`}
                  onClick={() => onFeedback(message.id, false)}
                  aria-label="Dislike response"
                  title="Needs improvement"
                >
                  <ThumbsDown size={13} />
                </button>
              </>
            )}

            {isLastAssistantMessage && !isStreaming && (
              <button
                type="button"
                className={styles.actionBtn}
                onClick={onRegenerate}
                aria-label="Regenerate reply"
              >
                <RotateCcw size={13} />
                <span>Regenerate</span>
              </button>
            )}
          </div>
        )}
      </div>
    </div>
  );
}
