import { useEffect, useMemo, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { ArrowDown, FileDown, Menu, PanelLeftOpen, Share2, X } from 'lucide-react';
import { Composer } from '../components/Composer';
import { MessageItem } from '../components/MessageItem';
import { ProjectModal } from '../components/ProjectModal';
import { PromptLibraryDrawer } from '../components/PromptLibraryDrawer';
import { ShareChatModal } from '../components/ShareChatModal';
import { Sidebar } from '../components/Sidebar';
import { WelcomeScreen } from '../components/WelcomeScreen';
import { useAuth } from '../context/AuthContext';
import { useChat } from '../context/ChatContext';
import { useWorkspace } from '../context/WorkspaceContext';
import { exportConversationAsPdf } from '../utils/exportPdf';
import styles from './ChatPage.module.css';

export function ChatPage() {
  const { user } = useAuth();
  const {
    activeConversation,
    activeConversationId,
    messages,
    loadingMessages,
    isStreaming,
    error,
    clearError,
    sendMessage,
    uploadAttachment,
    submitFeedback,
    stopStreaming,
    regenerateLastReply,
    editLastUserMessage,
  } = useChat();

  const {
    activeProject,
    activeProjectId,
    createProject,
    updateProject,
    assignChatToProject,
  } = useWorkspace();

  const [searchParams, setSearchParams] = useSearchParams();
  const [initialPrompt, setInitialPrompt] = useState('');
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const [showScrollBottom, setShowScrollBottom] = useState(false);
  const [projectModalState, setProjectModalState] = useState({ open: false, project: null });
  const [promptLibraryOpen, setPromptLibraryOpen] = useState(false);
  const [shareOpen, setShareOpen] = useState(false);
  const scrollContainerRef = useRef(null);
  const shouldAutoScrollRef = useRef(true);
  const prevConversationIdRef = useRef(activeConversationId);

  // When a brand-new chat is created while a project is active, assign it automatically
  useEffect(() => {
    if (!prevConversationIdRef.current && activeConversationId && activeProjectId) {
      assignChatToProject(activeConversationId, activeProjectId);
    }
    prevConversationIdRef.current = activeConversationId;
  }, [activeConversationId, activeProjectId, assignChatToProject]);

  useEffect(() => {
    const promptParam = searchParams.get('prompt');
    if (promptParam) {
      setInitialPrompt(promptParam);
      const next = new URLSearchParams(searchParams);
      next.delete('prompt');
      setSearchParams(next, { replace: true });
    }
  }, [searchParams, setSearchParams]);

  const lastUserMessageId = useMemo(() => {
    for (let i = messages.length - 1; i >= 0; i -= 1) {
      if (messages[i].role === 'user') return messages[i].id;
    }
    return null;
  }, [messages]);

  const lastAssistantMessageId = useMemo(() => {
    for (let i = messages.length - 1; i >= 0; i -= 1) {
      if (messages[i].role === 'assistant') return messages[i].id;
    }
    return null;
  }, [messages]);

  const handleScroll = () => {
    const el = scrollContainerRef.current;
    if (!el) return;
    const distanceFromBottom = el.scrollHeight - el.scrollTop - el.clientHeight;
    shouldAutoScrollRef.current = distanceFromBottom < 100;
    setShowScrollBottom(distanceFromBottom > 180);
  };

  const scrollToBottom = () => {
    const el = scrollContainerRef.current;
    if (!el) return;
    shouldAutoScrollRef.current = true;
    el.scrollTo({ top: el.scrollHeight, behavior: 'smooth' });
    setShowScrollBottom(false);
  };

  useEffect(() => {
    const el = scrollContainerRef.current;
    if (!el || !shouldAutoScrollRef.current) return;
    el.scrollTop = el.scrollHeight;
  }, [messages]);

  const handleSend = (text, attachments = []) => {
    shouldAutoScrollRef.current = true;
    const isFirstMessageInProject = activeProject?.instructions && messages.length === 0;
    const finalText = isFirstMessageInProject
      ? `[Project context: ${activeProject.name} — ${activeProject.instructions}]\n\n${text}`
      : text;
    sendMessage(finalText, attachments);
    setInitialPrompt('');
  };

  return (
    <div className={styles.layout}>
      <Sidebar
        isOpen={sidebarOpen}
        isCollapsed={sidebarCollapsed}
        onClose={() => setSidebarOpen(false)}
        onToggleCollapse={() => setSidebarCollapsed((prev) => !prev)}
        onOpenCreateProject={() => setProjectModalState({ open: true, project: null })}
        onOpenEditProject={(project) => setProjectModalState({ open: true, project })}
        onOpenPromptLibrary={() => setPromptLibraryOpen(true)}
      />

      <main className={styles.main}>
        <header className={styles.header}>
          <div className={styles.headerLeft}>
            <button
              type="button"
              className={styles.menuBtn}
              onClick={() => setSidebarOpen(true)}
              aria-label="Open chat sidebar"
            >
              <Menu size={18} />
            </button>
            {sidebarCollapsed && (
              <button
                type="button"
                className={styles.expandBtn}
                onClick={() => setSidebarCollapsed(false)}
                aria-label="Expand sidebar"
                title="Open sidebar"
              >
                <PanelLeftOpen size={17} />
              </button>
            )}
            <span className={styles.headerTitle}>
              {activeConversation?.title || (activeProject ? activeProject.name : 'YuviAI Chat')}
            </span>
            {activeProject && (
              <span className={styles.projectBadge} title={activeProject.description || activeProject.instructions}>
                <span className={styles.projectBadgeDot} style={{ backgroundColor: activeProject.color }} />
                <span>{activeProject.name}</span>
              </span>
            )}
          </div>

          {messages.length > 0 && (
            <div className={styles.headerActions}>
              <button
                type="button"
                className={styles.exportBtn}
                onClick={() => setShareOpen(true)}
                aria-label="Share chat"
                title="Share chat"
              >
                <Share2 size={14} />
                <span>Share</span>
              </button>
              <button
                type="button"
                className={styles.exportBtn}
                onClick={() => exportConversationAsPdf(activeConversation, messages)}
                aria-label="Export chat as PDF"
                title="Save as PDF"
              >
                <FileDown size={14} />
                <span>Export PDF</span>
              </button>
            </div>
          )}
        </header>

        {error && (
          <div className={styles.errorBanner} role="alert">
            <span>{error}</span>
            <button
              type="button"
              className={styles.dismissBtn}
              onClick={clearError}
              aria-label="Dismiss error"
            >
              <X size={16} />
            </button>
          </div>
        )}

        {loadingMessages ? (
          <div className={styles.loadingCenter}>Loading conversation...</div>
        ) : messages.length === 0 ? (
          <WelcomeScreen userName={user?.displayName} onSelectPrompt={handleSend} />
        ) : (
          <div
            ref={scrollContainerRef}
            onScroll={handleScroll}
            className={styles.messagesArea}
          >
            <div className={styles.messagesInner}>
              {messages.map((message) => (
                <MessageItem
                  key={message.id}
                  message={message}
                  isLastUserMessage={message.id === lastUserMessageId}
                  isLastAssistantMessage={message.id === lastAssistantMessageId}
                  isStreaming={isStreaming}
                  onRegenerate={regenerateLastReply}
                  onEditLastUserMessage={editLastUserMessage}
                  onFeedback={submitFeedback}
                />
              ))}
            </div>
          </div>
        )}

        {showScrollBottom && messages.length > 0 && (
          <button
            type="button"
            className={styles.scrollBottomBtn}
            onClick={scrollToBottom}
            aria-label="Scroll to latest message"
            title="Scroll to bottom"
          >
            <ArrowDown size={16} />
          </button>
        )}

        <Composer
          onSend={handleSend}
          onStop={stopStreaming}
          onUploadFile={uploadAttachment}
          isStreaming={isStreaming}
          initialPrompt={initialPrompt}
        />
      </main>

      {projectModalState.open && (
        <ProjectModal
          initialProject={projectModalState.project}
          onSave={(data) => {
            if (projectModalState.project) {
              updateProject(projectModalState.project.id, data);
            } else {
              createProject(data);
            }
          }}
          onClose={() => setProjectModalState({ open: false, project: null })}
        />
      )}

      {promptLibraryOpen && (
        <PromptLibraryDrawer
          onSelectPrompt={(template) => setInitialPrompt(template)}
          onClose={() => setPromptLibraryOpen(false)}
        />
      )}

      {shareOpen && (
        <ShareChatModal
          conversation={activeConversation}
          messages={messages}
          onClose={() => setShareOpen(false)}
        />
      )}
    </div>
  );
}
