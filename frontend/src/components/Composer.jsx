import { useCallback, useEffect, useRef, useState } from 'react';
import {
  ArrowUp,
  Code2,
  FileCode,
  FileText,
  Image as ImageIcon,
  ListChecks,
  Mic,
  MicOff,
  Plus,
  Sparkles,
  Square,
  Upload,
  X,
} from 'lucide-react';
import { useSpeechInput } from '../hooks/useSpeechInput';
import { formatFileSize } from '../utils/formatFileSize';
import styles from './Composer.module.css';

const REPLY_MODES = [
  { id: 'simple', label: 'Explain simply', icon: Sparkles, prefix: 'Explain this in very simple terms: ' },
  { id: 'steps', label: 'Step-by-step', icon: ListChecks, prefix: 'Walk me through this step by step: ' },
  { id: 'code', label: 'Code only', icon: Code2, prefix: 'Reply concisely with clean code examples only: ' },
];

export function Composer({ onSend, onStop, onUploadFile, isStreaming, initialPrompt = '' }) {
  const [text, setText] = useState(initialPrompt);
  const [attachments, setAttachments] = useState([]);
  const [uploading, setUploading] = useState(false);
  const [uploadError, setUploadError] = useState('');
  const [menuOpen, setMenuOpen] = useState(false);
  const [isDragging, setIsDragging] = useState(false);
  const [activeMode, setActiveMode] = useState(null);

  const textareaRef = useRef(null);
  const menuRef = useRef(null);
  const imageInputRef = useRef(null);
  const pdfInputRef = useRef(null);
  const codeInputRef = useRef(null);
  const previewUrlsRef = useRef(new Set());

  useEffect(() => {
    if (initialPrompt) {
      setText(initialPrompt);
    }
  }, [initialPrompt]);

  useEffect(() => () => {
    previewUrlsRef.current.forEach((url) => URL.revokeObjectURL(url));
    previewUrlsRef.current.clear();
  }, []);

  useEffect(() => {
    if (!menuOpen) return;
    const handleClickOutside = (e) => {
      if (menuRef.current && !menuRef.current.contains(e.target)) {
        setMenuOpen(false);
      }
    };
    const handleEsc = (e) => {
      if (e.key === 'Escape') setMenuOpen(false);
    };
    document.addEventListener('mousedown', handleClickOutside);
    document.addEventListener('keydown', handleEsc);
    return () => {
      document.removeEventListener('mousedown', handleClickOutside);
      document.removeEventListener('keydown', handleEsc);
    };
  }, [menuOpen]);

  const handleTranscript = useCallback((transcript) => {
    setText((prev) => (prev.trim() ? `${prev.trim()} ${transcript}` : transcript));
  }, []);

  const { isSupported: speechSupported, isListening, toggleListening } = useSpeechInput({
    onTranscript: handleTranscript,
  });

  useEffect(() => {
    const el = textareaRef.current;
    if (!el) return;
    el.style.height = 'auto';
    el.style.height = `${Math.min(el.scrollHeight, 200)}px`;
  }, [text]);

  const uploadFiles = useCallback(async (fileList) => {
    if (!onUploadFile || !fileList?.length) return;

    const files = Array.from(fileList).slice(0, Math.max(0, 5 - attachments.length));
    if (files.length === 0) {
      setUploadError('You can attach up to 5 files per message.');
      return;
    }

    setUploadError('');
    setUploading(true);
    try {
      for (const file of files) {
        const saved = await onUploadFile(file);
        let previewUrl = null;
        if (file.type?.startsWith('image/') && typeof URL.createObjectURL === 'function') {
          previewUrl = URL.createObjectURL(file);
          previewUrlsRef.current.add(previewUrl);
        }
        setAttachments((prev) => [...prev, { ...saved, previewUrl }]);
      }
    } catch (err) {
      setUploadError(err.message || 'Could not upload file.');
    } finally {
      setUploading(false);
    }
  }, [attachments.length, onUploadFile]);

  const handleFileChange = async (e) => {
    const files = e.target.files;
    setMenuOpen(false);
    await uploadFiles(files);
    e.target.value = '';
  };

  const removeAttachment = (att) => {
    if (att.previewUrl) {
      URL.revokeObjectURL(att.previewUrl);
      previewUrlsRef.current.delete(att.previewUrl);
    }
    setAttachments((prev) => prev.filter((a) => a.id !== att.id));
  };

  const handleDragOver = (e) => {
    if (!onUploadFile) return;
    e.preventDefault();
    setIsDragging(true);
  };

  const handleDragLeave = (e) => {
    if (!e.currentTarget.contains(e.relatedTarget)) {
      setIsDragging(false);
    }
  };

  const handleDrop = async (e) => {
    if (!onUploadFile) return;
    e.preventDefault();
    setIsDragging(false);
    if (e.dataTransfer?.files?.length) {
      await uploadFiles(e.dataTransfer.files);
    }
  };

  const handlePaste = async (e) => {
    if (!onUploadFile) return;
    const items = Array.from(e.clipboardData?.items || []);
    const imageFiles = items
      .filter((item) => item.kind === 'file' && item.type.startsWith('image/'))
      .map((item) => item.getAsFile())
      .filter(Boolean);

    if (imageFiles.length > 0) {
      await uploadFiles(imageFiles);
    }
  };

  const handleSubmit = () => {
    const trimmed = text.trim();
    if (!trimmed || isStreaming || uploading) return;

    const finalPrompt = activeMode ? `${activeMode.prefix}${trimmed}` : trimmed;
    onSend(
      finalPrompt,
      attachments.map(({ previewUrl: _previewUrl, ...rest }) => rest)
    );

    attachments.forEach((a) => {
      if (a.previewUrl) {
        URL.revokeObjectURL(a.previewUrl);
        previewUrlsRef.current.delete(a.previewUrl);
      }
    });

    setText('');
    setAttachments([]);
    setActiveMode(null);
    setUploadError('');
  };

  const handleKeyDown = (e) => {
    if (e.key === 'Enter' && !e.shiftKey) {
      e.preventDefault();
      handleSubmit();
    }
  };

  const getFileIcon = (kind) => {
    if (kind === 'image') return <ImageIcon size={16} aria-hidden="true" />;
    if (kind === 'pdf') return <FileText size={16} aria-hidden="true" />;
    return <FileCode size={16} aria-hidden="true" />;
  };

  return (
    <div className={styles.outer}>
      <div className={styles.inner}>
        {(attachments.length > 0 || activeMode || uploading) && (
          <div className={styles.chipRow}>
            {activeMode && (
              <span className={styles.modePill}>
                <span>{activeMode.label}</span>
                <button
                  type="button"
                  className={styles.chipRemove}
                  onClick={() => setActiveMode(null)}
                  aria-label="Clear reply mode"
                >
                  <X size={12} />
                </button>
              </span>
            )}

            {attachments.map((att) => (
              <span key={att.id} className={styles.attachmentCard}>
                {att.previewUrl ? (
                  <img src={att.previewUrl} alt={att.originalFileName} className={styles.thumb} />
                ) : (
                  <span className={styles.fileIconBox}>{getFileIcon(att.kind)}</span>
                )}
                <span className={styles.fileMeta}>
                  <span className={styles.fileName} title={att.originalFileName}>
                    {att.originalFileName}
                  </span>
                  <span className={styles.fileSize}>{formatFileSize(att.sizeBytes)}</span>
                </span>
                <button
                  type="button"
                  className={styles.chipRemove}
                  onClick={() => removeAttachment(att)}
                  aria-label={`Remove ${att.originalFileName}`}
                >
                  <X size={13} />
                </button>
              </span>
            ))}

            {uploading && <span className={styles.uploadingText}>Uploading...</span>}
          </div>
        )}

        {uploadError && <p className={styles.uploadError} role="alert">{uploadError}</p>}

        <div
          className={`${styles.box} ${isDragging ? styles.dragOver : ''}`}
          onDragOver={handleDragOver}
          onDragLeave={handleDragLeave}
          onDrop={handleDrop}
        >
          {isDragging && (
            <div className={styles.dropOverlay}>
              <Upload size={18} aria-hidden="true" />
              <span>Drop images, PDFs, or text/code files</span>
            </div>
          )}

          {onUploadFile && (
            <div ref={menuRef} className={styles.menuAnchor}>
              <input
                ref={imageInputRef}
                type="file"
                accept="image/png,image/jpeg,image/webp,image/gif"
                multiple
                onChange={handleFileChange}
                className="sr-only"
                aria-label="Upload image"
              />
              <input
                ref={pdfInputRef}
                type="file"
                accept=".pdf,application/pdf"
                multiple
                onChange={handleFileChange}
                className="sr-only"
                aria-label="Upload PDF"
              />
              <input
                ref={codeInputRef}
                type="file"
                accept=".txt,.md,.csv,.json,.xml,.log,.cs,.js,.jsx,.ts,.tsx,.py,.sql,.css,.html"
                multiple
                onChange={handleFileChange}
                className="sr-only"
                aria-label="Upload text or code file"
              />

              <button
                type="button"
                className={`${styles.toolBtn} ${menuOpen ? styles.plusActive : ''}`}
                onClick={() => setMenuOpen((prev) => !prev)}
                disabled={isStreaming || uploading}
                aria-label="Add files or tools"
                aria-expanded={menuOpen}
                title="Add image, PDF, or file"
              >
                <Plus size={19} />
              </button>

              {menuOpen && (
                <div className={styles.menu} role="menu">
                  <div className={styles.menuSectionLabel}>Attach</div>
                  <button
                    type="button"
                    role="menuitem"
                    className={styles.menuItem}
                    onClick={() => imageInputRef.current?.click()}
                  >
                    <ImageIcon size={16} className={styles.menuIcon} aria-hidden="true" />
                    <span>Upload image</span>
                  </button>
                  <button
                    type="button"
                    role="menuitem"
                    className={styles.menuItem}
                    onClick={() => pdfInputRef.current?.click()}
                  >
                    <FileText size={16} className={styles.menuIcon} aria-hidden="true" />
                    <span>Upload PDF document</span>
                  </button>
                  <button
                    type="button"
                    role="menuitem"
                    className={styles.menuItem}
                    onClick={() => codeInputRef.current?.click()}
                  >
                    <FileCode size={16} className={styles.menuIcon} aria-hidden="true" />
                    <span>Upload text, CSV, or code</span>
                  </button>

                  <div className={styles.menuDivider} />
                  <div className={styles.menuSectionLabel}>Reply style</div>
                  {REPLY_MODES.map((mode) => {
                    const ModeIcon = mode.icon;
                    return (
                      <button
                        key={mode.id}
                        type="button"
                        role="menuitem"
                        className={styles.menuItem}
                        onClick={() => {
                          setActiveMode(mode);
                          setMenuOpen(false);
                          textareaRef.current?.focus();
                        }}
                      >
                        <ModeIcon size={16} className={styles.menuIcon} aria-hidden="true" />
                        <span>{mode.label}</span>
                      </button>
                    );
                  })}
                </div>
              )}
            </div>
          )}

          <textarea
            ref={textareaRef}
            rows={1}
            value={text}
            onChange={(e) => setText(e.target.value)}
            onKeyDown={handleKeyDown}
            onPaste={handlePaste}
            placeholder="Message YuviAI... (drop files or paste images)"
            className={styles.textarea}
            aria-label="Message input"
          />

          {speechSupported && (
            <button
              type="button"
              className={`${styles.toolBtn} ${isListening ? styles.listening : ''}`}
              onClick={toggleListening}
              disabled={isStreaming}
              aria-label={isListening ? 'Stop voice input' : 'Start voice input'}
              title={isListening ? 'Stop voice input' : 'Voice input'}
            >
              {isListening ? <MicOff size={18} /> : <Mic size={18} />}
            </button>
          )}

          {isStreaming ? (
            <button
              type="button"
              className={styles.stopBtn}
              onClick={onStop}
              aria-label="Stop generating"
              title="Stop generating"
            >
              <Square size={14} fill="currentColor" />
            </button>
          ) : (
            <button
              type="button"
              className={styles.sendBtn}
              onClick={handleSubmit}
              disabled={!text.trim() || uploading}
              aria-label="Send message"
              title="Send message"
            >
              <ArrowUp size={18} strokeWidth={2.5} />
            </button>
          )}
        </div>
        <p className={styles.hint}>
          Enter to send · Shift+Enter for new line · Drag &amp; drop or paste images (max 5 MB)
        </p>
      </div>
    </div>
  );
}
