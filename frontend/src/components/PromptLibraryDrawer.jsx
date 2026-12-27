import { useState } from 'react';
import { ArrowUpRight, BookMarked, Plus, Trash2, X } from 'lucide-react';
import { useWorkspace } from '../context/WorkspaceContext';
import styles from './PromptLibraryDrawer.module.css';

export function PromptLibraryDrawer({ onSelectPrompt, onClose }) {
  const { allPrompts, addCustomPrompt, deleteCustomPrompt } = useWorkspace();
  const [search, setSearch] = useState('');
  const [showAdd, setShowAdd] = useState(false);
  const [title, setTitle] = useState('');
  const [category, setCategory] = useState('Custom');
  const [text, setText] = useState('');

  const filtered = allPrompts.filter((p) => {
    const q = search.trim().toLowerCase();
    if (!q) return true;
    return (
      p.title.toLowerCase().includes(q) ||
      p.category.toLowerCase().includes(q) ||
      p.text.toLowerCase().includes(q)
    );
  });

  const handleCreate = (e) => {
    e.preventDefault();
    if (!title.trim() || !text.trim()) return;
    addCustomPrompt({ title, category, text });
    setTitle('');
    setCategory('Custom');
    setText('');
    setShowAdd(false);
  };

  return (
    <div
      className={styles.backdrop}
      onClick={(e) => {
        if (e.target === e.currentTarget) onClose();
      }}
      role="dialog"
      aria-modal="true"
      aria-label="Prompt library"
    >
      <div className={styles.drawer}>
        <div className={styles.header}>
          <div className={styles.titleRow}>
            <BookMarked size={19} color="var(--accent)" aria-hidden="true" />
            <h2 className={styles.title}>Prompt Library</h2>
          </div>
          <button
            type="button"
            className={styles.closeBtn}
            onClick={onClose}
            aria-label="Close prompt library"
          >
            <X size={18} />
          </button>
        </div>

        <div className={styles.controls}>
          <div className={styles.searchRow}>
            <input
              type="search"
              placeholder="Search developer prompts..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              className={styles.searchInput}
              aria-label="Search prompts"
            />
            <button
              type="button"
              className={styles.addToggleBtn}
              onClick={() => setShowAdd((prev) => !prev)}
            >
              <Plus size={14} />
              <span>Save new</span>
            </button>
          </div>

          {showAdd && (
            <form className={styles.addForm} onSubmit={handleCreate}>
              <input
                type="text"
                required
                placeholder="Prompt title (e.g., Fix CORS Error)"
                value={title}
                onChange={(e) => setTitle(e.target.value)}
                className={styles.searchInput}
              />
              <input
                type="text"
                placeholder="Category (e.g., Debugging, .NET, React)"
                value={category}
                onChange={(e) => setCategory(e.target.value)}
                className={styles.searchInput}
              />
              <textarea
                required
                placeholder="Write your reusable prompt template..."
                value={text}
                onChange={(e) => setText(e.target.value)}
                className={styles.textarea}
              />
              <div className={styles.saveRow}>
                <button
                  type="button"
                  className={styles.deleteBtn}
                  onClick={() => setShowAdd(false)}
                >
                  Cancel
                </button>
                <button type="submit" className={styles.addToggleBtn}>
                  Save prompt
                </button>
              </div>
            </form>
          )}
        </div>

        <div className={styles.list}>
          {filtered.length === 0 ? (
            <p className={styles.preview}>No prompts match your search.</p>
          ) : (
            filtered.map((item) => (
              <div key={item.id} className={styles.card}>
                <div className={styles.cardTop}>
                  <span className={styles.cardTitle}>{item.title}</span>
                  <span className={styles.category}>{item.category}</span>
                </div>
                <p className={styles.preview}>{item.text}</p>
                <div className={styles.cardActions}>
                  <button
                    type="button"
                    className={styles.useBtn}
                    onClick={() => {
                      onSelectPrompt(item.text);
                      onClose();
                    }}
                  >
                    <span>Use prompt</span>
                    <ArrowUpRight size={14} aria-hidden="true" />
                  </button>

                  {item.isCustom && (
                    <button
                      type="button"
                      className={styles.deleteBtn}
                      onClick={() => deleteCustomPrompt(item.id)}
                      aria-label={`Delete ${item.title}`}
                    >
                      <Trash2 size={14} />
                    </button>
                  )}
                </div>
              </div>
            ))
          )}
        </div>
      </div>
    </div>
  );
}
