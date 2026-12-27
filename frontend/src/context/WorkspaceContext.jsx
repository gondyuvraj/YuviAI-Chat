import { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { useAuth } from './AuthContext';

const WorkspaceContext = createContext(null);

export const PROJECT_COLORS = [
  { id: 'amber', hex: '#facc15', label: 'Gold' },
  { id: 'orange', hex: '#f59e0b', label: 'Amber' },
  { id: 'emerald', hex: '#34d399', label: 'Emerald' },
  { id: 'sky', hex: '#38bdf8', label: 'Sky' },
  { id: 'rose', hex: '#fb7185', label: 'Rose' },
  { id: 'violet', hex: '#a78bfa', label: 'Violet' },
];

export const BUILTIN_PROMPTS = [
  {
    id: 'builtin-debug',
    category: 'Debugging',
    title: 'Find & Fix Bug',
    text: 'Help me debug this error. Explain the root cause simply, then show the exact fixed code:\n\n[Paste error or code here]',
  },
  {
    id: 'builtin-review',
    category: 'Code Review',
    title: 'Senior Code Review',
    text: 'Review the following code for bugs, security risks, performance issues, and readability. Suggest concrete improvements:\n\n[Paste code here]',
  },
  {
    id: 'builtin-tests',
    category: 'Testing',
    title: 'Generate Unit Tests',
    text: 'Write clean unit tests (happy path + edge cases) for this function/service:\n\n[Paste code here]',
  },
  {
    id: 'builtin-sql',
    category: 'Database',
    title: 'Optimize SQL Query',
    text: 'Analyze this SQL query, suggest better indexes or rewrites for MySQL 8, and explain why it will be faster:\n\n[Paste SQL query here]',
  },
  {
    id: 'builtin-explain',
    category: 'Learning',
    title: 'Explain Code Simply',
    text: 'Explain how this code works line by line in simple language with a real-world analogy:\n\n[Paste code here]',
  },
  {
    id: 'builtin-api',
    category: 'Architecture',
    title: 'Design REST API',
    text: 'Design clean REST API endpoints, DTOs, status codes, and database schema for this feature:\n\n[Describe your feature]',
  },
  {
    id: 'builtin-interview',
    category: 'Interview',
    title: 'Mock Interview Coach',
    text: 'Ask me 5 realistic technical interview questions on [Topic, e.g., ASP.NET Core / Java OOPs / SQL]. Wait for my answer after each one and give feedback.',
  },
  {
    id: 'builtin-refactor',
    category: 'Code Review',
    title: 'Refactor Cleanly',
    text: 'Refactor this code to be shorter, cleaner, and easier to maintain without changing its behavior:\n\n[Paste code here]',
  },
];

function loadJson(key, fallback) {
  try {
    const raw = localStorage.getItem(key);
    return raw ? JSON.parse(raw) : fallback;
  } catch {
    return fallback;
  }
}

export function WorkspaceProvider({ children }) {
  const { user } = useAuth();
  const storageSuffix = user?.id || 'guest';
  const projectsKey = `yuviai_projects_${storageSuffix}`;
  const assignmentsKey = `yuviai_project_chats_${storageSuffix}`;
  const promptsKey = `yuviai_custom_prompts_${storageSuffix}`;

  const [projects, setProjects] = useState([]);
  const [chatProjectMap, setChatProjectMap] = useState({});
  const [customPrompts, setCustomPrompts] = useState([]);
  const [activeProjectId, setActiveProjectId] = useState(null);

  useEffect(() => {
    setProjects(loadJson(projectsKey, []));
    setChatProjectMap(loadJson(assignmentsKey, {}));
    setCustomPrompts(loadJson(promptsKey, []));
    setActiveProjectId(null);
  }, [projectsKey, assignmentsKey, promptsKey]);

  const persistProjects = useCallback((next) => {
    setProjects(next);
    try { localStorage.setItem(projectsKey, JSON.stringify(next)); } catch { /* ignore */ }
  }, [projectsKey]);

  const persistAssignments = useCallback((next) => {
    setChatProjectMap(next);
    try { localStorage.setItem(assignmentsKey, JSON.stringify(next)); } catch { /* ignore */ }
  }, [assignmentsKey]);

  const persistCustomPrompts = useCallback((next) => {
    setCustomPrompts(next);
    try { localStorage.setItem(promptsKey, JSON.stringify(next)); } catch { /* ignore */ }
  }, [promptsKey]);

  const createProject = useCallback(({ name, description = '', instructions = '', color = '#facc15' }) => {
    const project = {
      id: `proj_${Date.now()}_${Math.random().toString(36).slice(2, 7)}`,
      name: name.trim(),
      description: description.trim(),
      instructions: instructions.trim(),
      color,
      createdAt: new Date().toISOString(),
    };
    persistProjects([project, ...projects]);
    return project;
  }, [projects, persistProjects]);

  const updateProject = useCallback((id, updates) => {
    persistProjects(projects.map((p) => (p.id === id ? { ...p, ...updates } : p)));
  }, [projects, persistProjects]);

  const deleteProject = useCallback((id) => {
    persistProjects(projects.filter((p) => p.id !== id));
    const nextMap = { ...chatProjectMap };
    Object.keys(nextMap).forEach((chatId) => {
      if (nextMap[chatId] === id) delete nextMap[chatId];
    });
    persistAssignments(nextMap);
    if (activeProjectId === id) setActiveProjectId(null);
  }, [projects, chatProjectMap, activeProjectId, persistProjects, persistAssignments]);

  const assignChatToProject = useCallback((conversationId, projectId) => {
    if (!conversationId) return;
    const nextMap = { ...chatProjectMap };
    if (!projectId) {
      delete nextMap[conversationId];
    } else {
      nextMap[conversationId] = projectId;
    }
    persistAssignments(nextMap);
  }, [chatProjectMap, persistAssignments]);

  const addCustomPrompt = useCallback(({ title, category = 'Custom', text }) => {
    const item = {
      id: `prompt_${Date.now()}`,
      title: title.trim(),
      category: category.trim() || 'Custom',
      text: text.trim(),
      isCustom: true,
    };
    persistCustomPrompts([item, ...customPrompts]);
    return item;
  }, [customPrompts, persistCustomPrompts]);

  const deleteCustomPrompt = useCallback((id) => {
    persistCustomPrompts(customPrompts.filter((p) => p.id !== id));
  }, [customPrompts, persistCustomPrompts]);

  const activeProject = projects.find((p) => p.id === activeProjectId) || null;

  return (
    <WorkspaceContext.Provider
      value={{
        projects,
        chatProjectMap,
        activeProject,
        activeProjectId,
        setActiveProjectId,
        createProject,
        updateProject,
        deleteProject,
        assignChatToProject,
        customPrompts,
        allPrompts: [...customPrompts, ...BUILTIN_PROMPTS],
        addCustomPrompt,
        deleteCustomPrompt,
      }}
    >
      {children}
    </WorkspaceContext.Provider>
  );
}

export function useWorkspace() {
  const ctx = useContext(WorkspaceContext);
  if (!ctx) {
    throw new Error('useWorkspace must be used within WorkspaceProvider');
  }
  return ctx;
}
