import { useState } from 'react';
import { Link } from 'react-router-dom';
import {
  BookMarked,
  Check,
  ChevronDown,
  ChevronRight,
  Folder,
  FolderInput,
  FolderPlus,
  LogOut,
  MessageCircle,
  Moon,
  PanelLeftClose,
  Pencil,
  Pin,
  PinOff,
  Plus,
  Search,
  Shield,
  SlidersHorizontal,
  SquarePen,
  Sun,
  Trash2,
  X,
} from 'lucide-react';
import { useAuth } from '../context/AuthContext';
import { useChat } from '../context/ChatContext';
import { useTheme } from '../context/ThemeContext';
import { useWorkspace } from '../context/WorkspaceContext';
import { BrandLogo } from './BrandLogo';
import styles from './Sidebar.module.css';

function getInitials(name) {
  if (!name) return 'Y';
  const parts = name.trim().split(/\s+/).slice(0, 2);
  return parts.map((p) => p[0]?.toUpperCase() || '').join('') || 'Y';
}

export function Sidebar({
  isOpen,
  isCollapsed = false,
  onClose,
  onToggleCollapse,
  onOpenCreateProject,
  onOpenEditProject,
  onOpenPromptLibrary,
}) {
  const { user, isAdmin, logout } = useAuth();
  const { theme, toggleTheme } = useTheme();
  const {
    conversations,
    activeConversationId,
    searchQuery,
    setSearchQuery,
    loadingConversations,
    selectConversation,
    startNewChat,
    renameConversation,
    togglePinConversation,
    deleteConversation,
  } = useChat();

  const {
    projects,
    chatProjectMap,
    activeProjectId,
    setActiveProjectId,
    deleteProject,
    assignChatToProject,
  } = useWorkspace();

  const [searchOpen, setSearchOpen] = useState(false);
  const [editingId, setEditingId] = useState(null);
  const [editingTitle, setEditingTitle] = useState('');
  const [expandedProjects, setExpandedProjects] = useState({});
  const [moveMenuChatId, setMoveMenuChatId] = useState(null);

  const pinned = conversations.filter((c) => c.isPinned);
  const recent = conversations.filter((c) => !c.isPinned && !chatProjectMap[c.id]);

  const handleNewChat = (projectId = null) => {
    setActiveProjectId(projectId);
    startNewChat();
    onClose();
  };

  const handleSelect = (conversation) => {
    setActiveProjectId(chatProjectMap[conversation.id] || null);
    setMoveMenuChatId(null);
    selectConversation(conversation.id);
    onClose();
  };

  const startRename = (conversation) => {
    setEditingId(conversation.id);
    setEditingTitle(conversation.title);
    setMoveMenuChatId(null);
  };

  const submitRename = async (conversationId) => {
    const trimmed = editingTitle.trim();
    if (trimmed) {
      await renameConversation(conversationId, trimmed);
    }
    setEditingId(null);
    setEditingTitle('');
  };

  const handleDelete = async (conversation) => {
    setMoveMenuChatId(null);
    if (window.confirm(`Delete "${conversation.title}"?`)) {
      await deleteConversation(conversation.id);
    }
  };

  const handleDeleteProject = (project) => {
    if (window.confirm(`Delete project "${project.name}"? (Chats inside will move back to Recents.)`)) {
      deleteProject(project.id);
    }
  };

  const toggleProjectExpand = (projectId) => {
    setExpandedProjects((prev) => ({ ...prev, [projectId]: prev[projectId] === false ? true : !prev[projectId] }));
  };

  const toggleSearch = () => {
    setSearchOpen((prev) => {
      if (prev) setSearchQuery('');
      return !prev;
    });
  };

  const renderItem = (conversation) => {
    const isActive = conversation.id === activeConversationId;
    const isEditing = editingId === conversation.id;
    const assignedProjectId = chatProjectMap[conversation.id] || null;

    return (
      <div
        key={conversation.id}
        className={`${styles.item} ${isActive ? styles.itemActive : ''}`}
      >
        {isEditing ? (
          <>
            <input
              type="text"
              value={editingTitle}
              onChange={(e) => setEditingTitle(e.target.value)}
              onKeyDown={(e) => {
                if (e.key === 'Enter') submitRename(conversation.id);
                if (e.key === 'Escape') setEditingId(null);
              }}
              className={styles.renameInput}
              aria-label="Rename conversation"
              autoFocus
            />
            <button
              type="button"
              className={styles.iconBtn}
              onClick={() => submitRename(conversation.id)}
              aria-label="Save title"
            >
              <Check size={14} />
            </button>
            <button
              type="button"
              className={styles.iconBtn}
              onClick={() => setEditingId(null)}
              aria-label="Cancel rename"
            >
              <X size={14} />
            </button>
          </>
        ) : (
          <>
            <button
              type="button"
              className={styles.itemBtn}
              onClick={() => handleSelect(conversation)}
              title={conversation.title}
            >
              {conversation.isPinned ? (
                <Pin size={14} className={styles.itemIcon} aria-hidden="true" />
              ) : (
                <MessageCircle size={14} className={styles.itemIcon} aria-hidden="true" />
              )}
              <span className={styles.itemTitle}>{conversation.title}</span>
            </button>

            <div className={styles.actions}>
              {projects.length > 0 && (
                <div className={styles.moveSelectWrap}>
                  <button
                    type="button"
                    className={styles.iconBtn}
                    onClick={() => setMoveMenuChatId((prev) => (prev === conversation.id ? null : conversation.id))}
                    aria-label="Move chat to project"
                    title="Move to project"
                  >
                    <FolderInput size={13} />
                  </button>
                  {moveMenuChatId === conversation.id && (
                    <div className={styles.moveMenu} role="menu">
                      {projects.map((p) => (
                        <button
                          key={p.id}
                          type="button"
                          className={styles.moveOption}
                          onClick={() => {
                            assignChatToProject(conversation.id, p.id);
                            setExpandedProjects((prev) => ({ ...prev, [p.id]: true }));
                            setMoveMenuChatId(null);
                          }}
                        >
                          <span className={styles.projectDot} style={{ backgroundColor: p.color }} />
                          <span className={styles.itemTitle}>{p.name}</span>
                          {assignedProjectId === p.id && <Check size={12} color="var(--accent)" />}
                        </button>
                      ))}
                      {assignedProjectId && (
                        <button
                          type="button"
                          className={styles.moveOption}
                          onClick={() => {
                            assignChatToProject(conversation.id, null);
                            setMoveMenuChatId(null);
                          }}
                        >
                          <X size={12} />
                          <span>Remove from project</span>
                        </button>
                      )}
                    </div>
                  )}
                </div>
              )}

              <button
                type="button"
                className={styles.iconBtn}
                onClick={() => togglePinConversation(conversation.id, !conversation.isPinned)}
                aria-label={conversation.isPinned ? 'Unpin conversation' : 'Pin conversation'}
                title={conversation.isPinned ? 'Unpin' : 'Pin'}
              >
                {conversation.isPinned ? <PinOff size={13} /> : <Pin size={13} />}
              </button>
              <button
                type="button"
                className={styles.iconBtn}
                onClick={() => startRename(conversation)}
                aria-label="Rename conversation"
                title="Rename"
              >
                <Pencil size={13} />
              </button>
              <button
                type="button"
                className={`${styles.iconBtn} ${styles.deleteBtn}`}
                onClick={() => handleDelete(conversation)}
                aria-label="Delete conversation"
                title="Delete"
              >
                <Trash2 size={13} />
              </button>
            </div>
          </>
        )}
      </div>
    );
  };

  const initials = getInitials(user?.displayName);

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
        aria-label="Chat navigation"
      >
        <div className={styles.topHeader}>
          <Link to="/chat" className={styles.brand} onClick={() => handleNewChat(null)}>
            <BrandLogo size={24} />
            <span>YuviAI</span>
          </Link>

          <div className={styles.headerIcons}>
            <button
              type="button"
              className={`${styles.headerIconBtn} ${searchOpen ? styles.headerIconActive : ''}`}
              onClick={toggleSearch}
              aria-label="Search chats"
              title="Search chats"
            >
              <Search size={17} />
            </button>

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

        {(searchOpen || searchQuery) && (
          <div className={styles.searchWrap}>
            <Search size={13} className={styles.searchIcon} aria-hidden="true" />
            <input
              type="search"
              placeholder="Search chats..."
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              className={styles.searchInput}
              aria-label="Search conversations"
              autoFocus
            />
          </div>
        )}

        {/* Primary ChatGPT-style developer menu */}
        <div className={styles.primaryNav}>
          <button type="button" className={styles.navRow} onClick={() => handleNewChat(null)}>
            <SquarePen size={16} className={styles.navRowIcon} aria-hidden="true" />
            <span>New chat</span>
          </button>

          {onOpenCreateProject && (
            <button
              type="button"
              className={styles.navRow}
              onClick={() => {
                onOpenCreateProject();
                onClose();
              }}
            >
              <FolderPlus size={16} className={styles.navRowIcon} aria-hidden="true" />
              <span>New project</span>
            </button>
          )}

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

          <Link to="/profile" className={styles.navRow} onClick={onClose}>
            <SlidersHorizontal size={16} className={styles.navRowIcon} aria-hidden="true" />
            <span>Custom instructions</span>
          </Link>

          {isAdmin && (
            <Link to="/admin" className={styles.navRow} onClick={onClose}>
              <Shield size={16} className={styles.navRowAccent} aria-hidden="true" />
              <span>Admin dashboard</span>
            </Link>
          )}
        </div>

        <nav className={styles.listArea}>
          {/* Pinned */}
          <div className={styles.group}>
            <div className={styles.sectionLabel}>Pinned</div>
            {pinned.length === 0 ? (
              <div className={styles.emptyNote}>No pinned chats</div>
            ) : (
              pinned.map(renderItem)
            )}
          </div>

          {/* Projects */}
          <div className={styles.group}>
            <div className={styles.sectionHeaderRow}>
              <div className={styles.sectionLabel}>Projects</div>
              {onOpenCreateProject && (
                <button
                  type="button"
                  className={styles.sectionAddBtn}
                  onClick={() => {
                    onOpenCreateProject();
                    onClose();
                  }}
                  aria-label="Create project"
                  title="Create project"
                >
                  <Plus size={14} />
                </button>
              )}
            </div>

            {projects.length === 0 ? (
              <div className={styles.emptyNote}>No projects yet</div>
            ) : (
              projects.map((project) => {
                const projectChats = conversations.filter((c) => chatProjectMap[c.id] === project.id);
                const isExpanded = Boolean(expandedProjects[project.id]);
                const isActiveProject = activeProjectId === project.id && !activeConversationId;

                return (
                  <div key={project.id}>
                    <div className={`${styles.projectRow} ${isActiveProject ? styles.projectRowActive : ''}`}>
                      <button
                        type="button"
                        className={styles.projectBtn}
                        onClick={() => toggleProjectExpand(project.id)}
                        title={project.description || project.name}
                      >
                        {isExpanded ? <ChevronDown size={13} /> : <ChevronRight size={13} />}
                        <Folder size={14} style={{ color: project.color, flexShrink: 0 }} aria-hidden="true" />
                        <span className={styles.itemTitle}>{project.name}</span>
                        {projectChats.length > 0 && (
                          <span className={styles.projectCount}>{projectChats.length}</span>
                        )}
                      </button>

                      <div className={styles.actions}>
                        <button
                          type="button"
                          className={styles.iconBtn}
                          onClick={() => handleNewChat(project.id)}
                          aria-label={`New chat in ${project.name}`}
                          title="New chat in project"
                        >
                          <Plus size={13} />
                        </button>
                        {onOpenEditProject && (
                          <button
                            type="button"
                            className={styles.iconBtn}
                            onClick={() => {
                              onOpenEditProject(project);
                              onClose();
                            }}
                            aria-label={`Edit ${project.name}`}
                            title="Edit project"
                          >
                            <Pencil size={12} />
                          </button>
                        )}
                        <button
                          type="button"
                          className={`${styles.iconBtn} ${styles.deleteBtn}`}
                          onClick={() => handleDeleteProject(project)}
                          aria-label={`Delete ${project.name}`}
                          title="Delete project"
                        >
                          <Trash2 size={12} />
                        </button>
                      </div>
                    </div>

                    {isExpanded && (
                      <div className={styles.projectChildren}>
                        {projectChats.length === 0 ? (
                          <div className={styles.emptyNote}>No chats in this project</div>
                        ) : (
                          projectChats.map(renderItem)
                        )}
                      </div>
                    )}
                  </div>
                );
              })
            )}
          </div>

          {/* Recents */}
          <div className={styles.group}>
            <div className={styles.sectionLabel}>Recents</div>
            {loadingConversations && conversations.length === 0 ? (
              <div className={styles.emptyNote}>Loading chats...</div>
            ) : recent.length === 0 ? (
              <div className={styles.emptyNote}>
                {searchQuery ? 'No matching chats.' : 'No recent chats yet.'}
              </div>
            ) : (
              recent.map(renderItem)
            )}
          </div>
        </nav>

        <div className={styles.footer}>
          <Link to="/profile" className={styles.profileBtn} onClick={onClose}>
            <div className={styles.avatar}>{initials}</div>
            <div className={styles.userMeta}>
              <span className={styles.userName}>{user?.displayName}</span>
              <span className={styles.userPlan}>{isAdmin ? 'Admin' : 'Free'}</span>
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

            <button
              type="button"
              className={styles.utilityBtn}
              onClick={logout}
              aria-label="Sign out"
              title="Sign out"
            >
              <LogOut size={16} />
            </button>
          </div>
        </div>
      </aside>
    </>
  );
}
