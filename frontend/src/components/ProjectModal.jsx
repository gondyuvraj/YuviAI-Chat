import { useState } from 'react';
import { FolderPlus, X } from 'lucide-react';
import { PROJECT_COLORS } from '../context/WorkspaceContext';
import styles from './ProjectModal.module.css';

export function ProjectModal({ initialProject = null, onSave, onClose }) {
  const [name, setName] = useState(initialProject?.name || '');
  const [description, setDescription] = useState(initialProject?.description || '');
  const [instructions, setInstructions] = useState(initialProject?.instructions || '');
  const [color, setColor] = useState(initialProject?.color || PROJECT_COLORS[0].hex);

  const handleSubmit = (e) => {
    e.preventDefault();
    if (!name.trim()) return;
    onSave({ name, description, instructions, color });
    onClose();
  };

  return (
    <div
      className={styles.backdrop}
      onClick={(e) => {
        if (e.target === e.currentTarget) onClose();
      }}
      role="dialog"
      aria-modal="true"
      aria-labelledby="project-modal-title"
    >
      <form className={styles.modal} onSubmit={handleSubmit}>
        <div className={styles.header}>
          <div className={styles.titleRow}>
            <FolderPlus size={20} color="var(--accent)" aria-hidden="true" />
            <h2 id="project-modal-title" className={styles.title}>
              {initialProject ? 'Edit project' : 'Create project'}
            </h2>
          </div>
          <button
            type="button"
            className={styles.closeBtn}
            onClick={onClose}
            aria-label="Close modal"
          >
            <X size={18} />
          </button>
        </div>

        <div className={styles.field}>
          <label htmlFor="projectName" className={styles.label}>Project name</label>
          <input
            id="projectName"
            type="text"
            required
            maxLength={60}
            className={styles.input}
            placeholder="e.g., Java Interview Prep, .NET Web API..."
            value={name}
            onChange={(e) => setName(e.target.value)}
            autoFocus
          />
        </div>

        <div className={styles.field}>
          <label htmlFor="projectDesc" className={styles.label}>Short note (optional)</label>
          <input
            id="projectDesc"
            type="text"
            maxLength={140}
            className={styles.input}
            placeholder="e.g., Spring Boot, OOPs, DSA notes"
            value={description}
            onChange={(e) => setDescription(e.target.value)}
          />
        </div>

        <div className={styles.field}>
          <label htmlFor="projectInstructions" className={styles.label}>
            Project instructions (optional)
          </label>
          <textarea
            id="projectInstructions"
            className={styles.textarea}
            maxLength={1000}
            placeholder="e.g., Always answer with clean Java 21 examples and explain time complexity."
            value={instructions}
            onChange={(e) => setInstructions(e.target.value)}
          />
          <span className={styles.hint}>
            Applied automatically whenever you send a message inside this project.
          </span>
        </div>

        <div className={styles.field}>
          <span className={styles.label}>Folder color</span>
          <div className={styles.colorRow}>
            {PROJECT_COLORS.map((c) => (
              <button
                key={c.id}
                type="button"
                className={`${styles.colorDot} ${color === c.hex ? styles.colorSelected : ''}`}
                style={{ backgroundColor: c.hex }}
                onClick={() => setColor(c.hex)}
                aria-label={`Select ${c.label} color`}
                title={c.label}
              />
            ))}
          </div>
        </div>

        <div className={styles.actions}>
          <button type="button" className={styles.cancelBtn} onClick={onClose}>
            Cancel
          </button>
          <button type="submit" className={styles.saveBtn} disabled={!name.trim()}>
            {initialProject ? 'Save changes' : 'Create project'}
          </button>
        </div>
      </form>
    </div>
  );
}
