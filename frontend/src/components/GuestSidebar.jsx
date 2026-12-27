import { Link } from 'react-router-dom';
import {
  BookMarked,
  FileUp,
  FolderPlus,
  Grid2x2,
  HelpCircle,
  LogIn,
  Moon,
  PanelLeftClose,
  SquarePen,
  Sun,
  UserPlus,
  X,
} from 'lucide-react';
import { BrandLogo } from './BrandLogo';
import { useTheme } from '../context/ThemeContext';
import styles from './Sidebar.module.css';

export function GuestSidebar({
  isOpen,
  isCollapsed = false,
  onClose,
  onToggleCollapse,
  onNewChat,
  onJumpToSection,
  onOpenPromptLibrary,
}) {
  const { theme, toggleTheme } = useTheme();

  return (
    <>
      {isOpen && (
        <div
          className={styles.backdrop}
          onClick={onClose}
          aria-hidden="true"
        />
      )}

      <aside
        className={`${styles.sidebar} ${isOpen ? styles.sidebarOpen : ''} ${isCollapsed ? styles.sidebarCollapsed : ''}`}
        aria-label="YuviAI navigation"
      >
        <div className={styles.topHeader}>
          <Link
            to="/"
            className={styles.brand}
            onClick={() => {
              onNewChat();
              onClose();
            }}
          >
            <BrandLogo size={24} />
            <span>YuviAI</span>
          </Link>

          <div className={styles.headerIcons}>
            {onToggleCollapse && (
              <button
                type="button"
                className={`${styles.headerIconBtn} ${styles.collapseDesktopBtn}`}
                onClick={onToggleCollapse}
                aria-label="Collapse sidebar"
                title="Collapse sidebar"
              >
                <PanelLeftClose size={17} />
              </button>
            )}
            <button
              type="button"
              className={`${styles.headerIconBtn} ${styles.closeMobileBtn}`}
              onClick={onClose}
              aria-label="Close sidebar"
            >
              <X size={18} />
            </button>
          </div>
        </div>

        <div className={styles.primaryNav}>
          <button
            type="button"
            className={styles.navRow}
            onClick={() => {
              onNewChat();
              onClose();
            }}
          >
            <SquarePen size={16} className={styles.navRowIcon} aria-hidden="true" />
            <span>New chat</span>
          </button>

          <Link to="/register" className={styles.navRow} onClick={onClose}>
            <FolderPlus size={16} className={styles.navRowIcon} aria-hidden="true" />
            <span>New project</span>
          </Link>

          {onOpenPromptLibrary && (
            <button
              type="button"
              className={styles.navRow}
              onClick={() => {
                onOpenPromptLibrary();
                onClose();
              }}
            >
              <BookMarked size={16} className={styles.navRowIcon} aria-hidden="true" />
              <span>Prompt library</span>
            </button>
          )}

          <Link to="/login" className={styles.navRow} onClick={onClose}>
            <FileUp size={16} className={styles.navRowIcon} aria-hidden="true" />
            <span>Upload PDF &amp; image</span>
          </Link>

          <button
            type="button"
            className={styles.navRow}
            onClick={() => {
              onJumpToSection('services');
              onClose();
            }}
          >
            <Grid2x2 size={16} className={styles.navRowIcon} aria-hidden="true" />
            <span>Services</span>
          </button>

          <button
            type="button"
            className={styles.navRow}
            onClick={() => {
              onJumpToSection('how-it-works');
              onClose();
            }}
          >
            <HelpCircle size={16} className={styles.navRowIcon} aria-hidden="true" />
            <span>How it works</span>
          </button>
        </div>

        <nav className={styles.listArea}>
          <div className={styles.group}>
            <div className={styles.sectionLabel}>Pinned</div>
            <div className={styles.emptyNote}>Sign in to pin chats</div>
          </div>

          <div className={styles.group}>
            <div className={styles.sectionLabel}>Recents</div>
            <div className={styles.emptyNote}>
              Guest chats aren&apos;t saved.{' '}
              <Link to="/register" onClick={onClose}>Sign up</Link> to keep history.
            </div>
          </div>
        </nav>

        <div className={styles.footer}>
          <Link to="/register" className={styles.profileBtn} onClick={onClose}>
            <div className={styles.avatar}>Y</div>
            <div className={styles.userMeta}>
              <span className={styles.userName}>Guest</span>
              <span className={styles.userPlan}>Sign up to save</span>
            </div>
          </Link>

          <div className={styles.footerIcons}>
            <button
              type="button"
              className={styles.utilityBtn}
              onClick={toggleTheme}
              aria-label={theme === 'dark' ? 'Switch to light theme' : 'Switch to dark theme'}
              title={theme === 'dark' ? 'Light theme' : 'Dark theme'}
            >
              {theme === 'dark' ? <Sun size={16} /> : <Moon size={16} />}
            </button>
            <Link
              to="/login"
              className={styles.utilityBtn}
              aria-label="Log in"
              title="Log in"
            >
              <LogIn size={16} />
            </Link>
            <Link
              to="/register"
              className={styles.utilityBtn}
              aria-label="Create account"
              title="Sign up"
            >
              <UserPlus size={16} />
            </Link>
          </div>
        </div>
      </aside>
    </>
  );
}
