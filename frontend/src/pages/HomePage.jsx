import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  ArrowRight,
  ArrowUp,
  Code2,
  FileCode,
  FileText,
  Image as ImageIcon,
  Menu,
  Mic,
  Moon,
  PanelLeftOpen,
  Plus,
  RotateCcw,
  ShieldCheck,
  Square,
  Sun,
  Wand2,
  Zap,
} from 'lucide-react';
import { streamSseRequest } from '../api/sseClient';
import { BrandLogo } from '../components/BrandLogo';
import { GuestSidebar } from '../components/GuestSidebar';
import { MarkdownRenderer } from '../components/MarkdownRenderer';
import { PromptLibraryDrawer } from '../components/PromptLibraryDrawer';
import { useTheme } from '../context/ThemeContext';
import styles from './HomePage.module.css';

const QUICK_PROMPTS = [
  'Explain JWT refresh token rotation simply',
  'Write a clean ASP.NET Core service in C#',
  'How does YuviAI handle SSE streaming?',
  'Help me prep for a .NET interview',
];

const SERVICES = [
  {
    icon: Zap,
    title: 'Real-Time AI Streaming',
    desc: 'Watch answers stream token by token over Server-Sent Events right here — no login required to try.',
    prompt: 'Show me how streaming AI responses work in YuviAI Chat',
  },
  {
    icon: Code2,
    title: 'Code & Safe Markdown',
    desc: 'Syntax-highlighted code blocks with one-click copy, tables, and sanitized Markdown rendering.',
    prompt: 'Show me a clean C# code example using dependency injection',
  },
  {
    icon: FileText,
    title: 'PDF, TXT & Image Q&A',
    desc: 'Upload documents or images (size and signature validated) and ask questions — available after sign in.',
    prompt: 'How does PDF and image Q&A work in YuviAI Chat?',
  },
  {
    icon: Mic,
    title: 'Voice Input',
    desc: 'Speak your prompts naturally using built-in browser speech recognition without installing extensions.',
    prompt: 'Give me tips for effective prompts with an AI assistant',
  },
  {
    icon: Wand2,
    title: 'Custom AI Instructions',
    desc: 'Personalize how YuviAI replies across every saved chat once you create your free account.',
    prompt: 'Suggest good custom instructions for a .NET developer',
  },
  {
    icon: ShieldCheck,
    title: 'Private & Secure by Design',
    desc: 'In-memory JWT tokens, rotating HttpOnly cookies, CSRF defense, strict ownership checks, and backend-only keys.',
    prompt: 'Explain how YuviAI protects user data and API keys',
  },
];

export function HomePage() {
  const { theme, toggleTheme } = useTheme();
  const [prompt, setPrompt] = useState('');
  const [guestMessages, setGuestMessages] = useState([]);
  const [isStreaming, setIsStreaming] = useState(false);
  const [attachMenuOpen, setAttachMenuOpen] = useState(false);
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const [promptLibraryOpen, setPromptLibraryOpen] = useState(false);

  const abortRef = useRef(null);
  const messagesEndRef = useRef(null);
  const attachMenuRef = useRef(null);
  const scrollContainerRef = useRef(null);

  const jumpToSection = (sectionId) => {
    const el = document.getElementById(sectionId);
    el?.scrollIntoView?.({ behavior: 'smooth', block: 'start' });
  };

  useEffect(() => {
    if (!attachMenuOpen) return;
    const onOutside = (e) => {
      if (attachMenuRef.current && !attachMenuRef.current.contains(e.target)) {
        setAttachMenuOpen(false);
      }
    };
    const onEsc = (e) => {
      if (e.key === 'Escape') setAttachMenuOpen(false);
    };
    document.addEventListener('mousedown', onOutside);
    document.addEventListener('keydown', onEsc);
    return () => {
      document.removeEventListener('mousedown', onOutside);
      document.removeEventListener('keydown', onEsc);
    };
  }, [attachMenuOpen]);

  const renderAttachMenu = (openDownward = false) => (
    <div ref={attachMenuRef} className={styles.attachAnchor}>
      <button
        type="button"
        className={styles.attachBtn}
        onClick={() => setAttachMenuOpen((prev) => !prev)}
        aria-label="Upload image, PDF, or file"
        aria-expanded={attachMenuOpen}
        title="Attach image, PDF, or code file"
      >
        <Plus size={19} />
      </button>

      {attachMenuOpen && (
        <div
          className={`${styles.attachMenu} ${openDownward ? styles.attachMenuTop : ''}`}
          role="menu"
        >
          <Link to="/login" className={styles.attachMenuItem} role="menuitem" onClick={() => setAttachMenuOpen(false)}>
            <ImageIcon size={16} color="var(--accent)" aria-hidden="true" />
            <span>Upload image</span>
          </Link>
          <Link to="/login" className={styles.attachMenuItem} role="menuitem" onClick={() => setAttachMenuOpen(false)}>
            <FileText size={16} color="var(--accent)" aria-hidden="true" />
            <span>Upload PDF document</span>
          </Link>
          <Link to="/login" className={styles.attachMenuItem} role="menuitem" onClick={() => setAttachMenuOpen(false)}>
            <FileCode size={16} color="var(--accent)" aria-hidden="true" />
            <span>Upload text, CSV, or code</span>
          </Link>
          <p className={styles.attachMenuNote}>
            <Link to="/register">Sign up</Link> or <Link to="/login">Log in</Link> to upload and analyze files securely.
          </p>
        </div>
      )}
    </div>
  );

  useEffect(() => {
    if (guestMessages.length > 0 && typeof messagesEndRef.current?.scrollIntoView === 'function') {
      messagesEndRef.current.scrollIntoView({ behavior: 'smooth', block: 'end' });
    }
  }, [guestMessages]);

  useEffect(() => () => abortRef.current?.abort(), []);

  const stopGuestStream = () => {
    abortRef.current?.abort();
    abortRef.current = null;
    setIsStreaming(false);
  };

  const resetGuestChat = () => {
    stopGuestStream();
    setGuestMessages([]);
    setPrompt('');
  };

  const sendGuestPrompt = async (rawText) => {
    const text = (rawText || '').trim();
    if (!text || isStreaming) {
      return;
    }

    setPrompt('');

    const history = guestMessages
      .filter((m) => !m.isError && m.content)
      .slice(-6)
      .map((m) => ({ role: m.role, content: m.content }));

    const userMsgId = `guest-u-${Date.now()}`;
    const assistantMsgId = `guest-a-${Date.now()}`;

    setGuestMessages((prev) => [
      ...prev,
      { id: userMsgId, role: 'user', content: text },
      { id: assistantMsgId, role: 'assistant', content: '', isStreaming: true },
    ]);

    const controller = new AbortController();
    abortRef.current = controller;
    setIsStreaming(true);

    try {
      await streamSseRequest('/public/chat', {
        method: 'POST',
        body: { message: text, history },
        signal: controller.signal,
        onEvent: (eventName, payload) => {
          if (eventName === 'delta') {
            setGuestMessages((prev) =>
              prev.map((m) =>
                m.id === assistantMsgId
                  ? { ...m, content: (m.content || '') + (payload.text || '') }
                  : m
              )
            );
          } else if (eventName === 'error') {
            setGuestMessages((prev) =>
              prev.map((m) =>
                m.id === assistantMsgId
                  ? {
                      ...m,
                      content: payload.message || 'Unable to generate a response.',
                      isStreaming: false,
                      isError: true,
                    }
                  : m
              )
            );
          } else if (eventName === 'done') {
            setGuestMessages((prev) =>
              prev.map((m) =>
                m.id === assistantMsgId ? { ...m, isStreaming: false } : m
              )
            );
          }
        },
      });
    } catch (err) {
      if (err?.name === 'AbortError') {
        setGuestMessages((prev) =>
          prev.map((m) =>
            m.id === assistantMsgId ? { ...m, isStreaming: false } : m
          )
        );
      } else {
        setGuestMessages((prev) =>
          prev.map((m) =>
            m.id === assistantMsgId
              ? {
                  ...m,
                  content: err.message || 'Could not reach YuviAI right now.',
                  isStreaming: false,
                  isError: true,
                }
              : m
          )
        );
      }
    } finally {
      if (abortRef.current === controller) {
        abortRef.current = null;
      }
      setIsStreaming(false);
    }
  };

  const handleHeroSubmit = (e) => {
    e.preventDefault();
    sendGuestPrompt(prompt);
  };

  const hasGuestChat = guestMessages.length > 0;

  return (
    <div className={styles.shell}>
      <GuestSidebar
        isOpen={sidebarOpen}
        isCollapsed={sidebarCollapsed}
        onClose={() => setSidebarOpen(false)}
        onToggleCollapse={() => setSidebarCollapsed((prev) => !prev)}
        onNewChat={resetGuestChat}
        onJumpToSection={jumpToSection}
        onOpenPromptLibrary={() => setPromptLibraryOpen(true)}
      />

      <div ref={scrollContainerRef} className={styles.page}>
        <header className={styles.nav}>
          <div className={styles.navLeft}>
            <button
              type="button"
              className={styles.mobileMenuBtn}
              onClick={() => setSidebarOpen(true)}
              aria-label="Open sidebar"
            >
              <Menu size={18} />
            </button>

            {sidebarCollapsed && (
              <button
                type="button"
                className={styles.expandSidebarBtn}
                onClick={() => setSidebarCollapsed(false)}
                aria-label="Expand sidebar"
                title="Open sidebar"
              >
                <PanelLeftOpen size={17} />
              </button>
            )}

            <Link to="/" className={styles.brand} onClick={resetGuestChat}>
              <BrandLogo size={26} />
              <span>YuviAI Chat</span>
            </Link>
          </div>

          <nav className={styles.navLinks} aria-label="Primary navigation">
            <a href="#services" className={styles.navLink}>Services</a>
            <a href="#how-it-works" className={styles.navLink}>How it works</a>

            <button
              type="button"
              className={styles.iconBtn}
              onClick={toggleTheme}
              aria-label={theme === 'dark' ? 'Switch to light theme' : 'Switch to dark theme'}
              title={theme === 'dark' ? 'Light theme' : 'Dark theme'}
            >
              {theme === 'dark' ? <Sun size={16} /> : <Moon size={16} />}
            </button>

            <Link to="/login" className={styles.ghostBtn}>Log in</Link>
            <Link to="/register" className={styles.primaryBtn}>
              <span>Get started</span>
              <ArrowRight size={15} />
            </Link>
          </nav>
        </header>

      <main className={styles.main}>
        {/* Hero OR Active Guest Chat */}
        {!hasGuestChat ? (
          <section className={styles.hero}>
            <h1 className={styles.heroTitle}>
              Ask anything, build faster with <span className={styles.gradientText}>YuviAI Chat</span>
            </h1>

            <p className={styles.heroSubtitle}>
              Try asking a question right now without logging in. Sign up anytime to save your chats,
              upload PDFs or images, and set custom instructions.
            </p>

            <form className={styles.promptForm} onSubmit={handleHeroSubmit}>
              {renderAttachMenu(true)}
              <input
                type="text"
                value={prompt}
                onChange={(e) => setPrompt(e.target.value)}
                placeholder="Ask YuviAI anything..."
                className={styles.promptInput}
                aria-label="Try a prompt"
              />
              <button
                type="submit"
                className={styles.promptSubmit}
                disabled={!prompt.trim()}
                aria-label="Send guest prompt"
                title="Send message"
              >
                <ArrowUp size={18} strokeWidth={2.5} />
              </button>
            </form>

            <div className={styles.quickPrompts}>
              {QUICK_PROMPTS.map((item) => (
                <button
                  key={item}
                  type="button"
                  className={styles.quickChip}
                  onClick={() => sendGuestPrompt(item)}
                >
                  {item}
                </button>
              ))}
            </div>

            <p className={styles.heroNote}>
              No account needed to chat. Sign in only when you want saved history, uploads, or profile settings.
            </p>
          </section>
        ) : (
          <section className={styles.guestChatWrap} aria-label="Guest chat session">
            <div className={styles.guestChatHeader}>
              <div className={styles.guestChatTitle}>
                <BrandLogo size={22} />
                <span>YuviAI Chat</span>
                <span className={styles.guestBadge}>Guest Mode</span>
              </div>
              <button type="button" className={styles.guestResetBtn} onClick={resetGuestChat}>
                <RotateCcw size={12} style={{ marginRight: 5, verticalAlign: 'middle' }} />
                New chat
              </button>
            </div>

            <div className={styles.guestMessages}>
              {guestMessages.map((msg) =>
                msg.role === 'user' ? (
                  <div key={msg.id} className={styles.guestUserMsg}>
                    {msg.content}
                  </div>
                ) : (
                  <div key={msg.id} className={styles.guestAssistantRow}>
                    <BrandLogo size={24} />
                    <div className={styles.guestAssistantBody}>
                      {msg.isError ? (
                        <div className={styles.guestError} role="alert">{msg.content}</div>
                      ) : msg.isStreaming && !msg.content ? (
                        <span style={{ color: 'var(--text-muted)', fontSize: '14px' }}>Thinking...</span>
                      ) : (
                        <MarkdownRenderer content={msg.content} />
                      )}
                    </div>
                  </div>
                )
              )}
              <div ref={messagesEndRef} />
            </div>

            <div className={styles.guestNotice}>
              <span>Guest chats aren&apos;t saved after closing this page.</span>
              <span>
                <Link to="/register">Sign up</Link> or <Link to="/login">Log in</Link> to save chats &amp; upload files.
              </span>
            </div>

            <form className={styles.guestComposer} onSubmit={handleHeroSubmit}>
              {renderAttachMenu(false)}
              <input
                type="text"
                value={prompt}
                onChange={(e) => setPrompt(e.target.value)}
                placeholder="Ask a follow-up question..."
                className={styles.promptInput}
                aria-label="Follow-up message"
              />
              {isStreaming ? (
                <button
                  type="button"
                  className={styles.guestStopBtn}
                  onClick={stopGuestStream}
                  aria-label="Stop generating"
                >
                  <Square size={13} fill="currentColor" />
                </button>
              ) : (
                <button
                  type="submit"
                  className={styles.promptSubmit}
                  disabled={!prompt.trim()}
                  aria-label="Send message"
                >
                  <ArrowUp size={17} strokeWidth={2.5} />
                </button>
              )}
            </form>
          </section>
        )}

        {/* Services */}
        <section id="services" className={styles.section}>
          <div className={styles.sectionHeader}>
            <h2 className={styles.sectionTitle}>Services inside YuviAI Chat</h2>
            <p className={styles.sectionDesc}>
              Click any service below to try it immediately in guest mode — or sign in for the full workspace.
            </p>
          </div>

          <div className={styles.grid}>
            {SERVICES.map((service) => {
              const Icon = service.icon;
              return (
                <article key={service.title} className={styles.serviceCard}>
                  <div className={styles.serviceIconWrap}>
                    <Icon size={20} aria-hidden="true" />
                  </div>
                  <h3 className={styles.serviceTitle}>{service.title}</h3>
                  <p className={styles.serviceDesc}>{service.desc}</p>
                  <button
                    type="button"
                    className={styles.serviceCta}
                    style={{ background: 'none', border: 'none', padding: '6px 0 0', alignSelf: 'flex-start' }}
                    onClick={() => {
                      window.scrollTo({ top: 0, behavior: 'smooth' });
                      sendGuestPrompt(service.prompt);
                    }}
                  >
                    <span>Try now</span>
                    <ArrowRight size={14} aria-hidden="true" />
                  </button>
                </article>
              );
            })}
          </div>
        </section>

        {/* How it works */}
        <section id="how-it-works" className={styles.section}>
          <div className={styles.sectionHeader}>
            <h2 className={styles.sectionTitle}>How it works</h2>
            <p className={styles.sectionDesc}>Start right away, then sign in when you need more.</p>
          </div>

          <div className={styles.stepsGrid}>
            <div className={styles.stepCard}>
              <span className={styles.stepNum}>1</span>
              <h3 className={styles.stepTitle}>Chat immediately</h3>
              <p className={styles.stepDesc}>
                Type a prompt above and get live streamed AI replies immediately — zero login required.
              </p>
            </div>
            <div className={styles.stepCard}>
              <span className={styles.stepNum}>2</span>
              <h3 className={styles.stepTitle}>Register or log in</h3>
              <p className={styles.stepDesc}>
                Unlock saved conversations, pinned chats, search, and custom AI instructions.
              </p>
            </div>
            <div className={styles.stepCard}>
              <span className={styles.stepNum}>3</span>
              <h3 className={styles.stepTitle}>Upload &amp; export</h3>
              <p className={styles.stepDesc}>
                Attach PDFs/TXT/images, dictate with voice, rate replies, and export chats as Markdown.
              </p>
            </div>
          </div>
        </section>

        {/* Bottom CTA */}
        <section className={styles.ctaBanner}>
          <h2 className={styles.ctaTitle}>Want to save your chats and upload files?</h2>
          <p className={styles.sectionDesc}>
            Create a free account in seconds to unlock your full YuviAI Chat workspace.
          </p>
          <div className={styles.ctaActions}>
            <Link to="/register" className={styles.primaryBtn}>
              <span>Create free account</span>
              <ArrowRight size={15} />
            </Link>
            <Link to="/login" className={styles.ghostBtn}>
              Log in
            </Link>
          </div>
        </section>

        <footer className={styles.footer}>
          <span>© {new Date().getFullYear()} YuviAI Chat</span>
          <span>Built with ASP.NET Core 10, MySQL 8.4, React &amp; Google Gemini</span>
        </footer>
      </main>
      </div>

      {promptLibraryOpen && (
        <PromptLibraryDrawer
          onSelectPrompt={(template) => setPrompt(template)}
          onClose={() => setPromptLibraryOpen(false)}
        />
      )}
    </div>
  );
}
