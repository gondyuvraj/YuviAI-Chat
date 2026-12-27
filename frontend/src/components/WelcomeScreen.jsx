import { Code2, Compass, Lightbulb, Sparkles } from 'lucide-react';
import { BrandLogo } from './BrandLogo';
import styles from './WelcomeScreen.module.css';

const SUGGESTIONS = [
  {
    icon: Code2,
    title: 'Write a C# example',
    desc: 'Show me Clean Architecture with a simple ASP.NET Core service.',
    prompt: 'Show me a C# code example of a clean ASP.NET Core service using dependency injection.',
  },
  {
    icon: Lightbulb,
    title: 'Explain a concept',
    desc: 'Break down JWT access tokens and refresh token rotation.',
    prompt: 'Explain how JWT access tokens and rotating refresh cookies work in simple language.',
  },
  {
    icon: Compass,
    title: 'Plan a feature',
    desc: 'Design a responsive chat UI with dark/light CSS variables.',
    prompt: 'Help me design a responsive React chat interface using CSS Modules and CSS variables.',
  },
  {
    icon: Sparkles,
    title: 'Interview prep',
    desc: 'Quiz me on Entity Framework Core and SQL indexing.',
    prompt: 'Ask me 3 practical interview questions about EF Core and MySQL indexing.',
  },
];

export function WelcomeScreen({ userName, onSelectPrompt }) {
  const firstName = userName ? userName.split(' ')[0] : 'there';

  return (
    <div className={styles.container}>
      <div className={styles.logoWrap}>
        <BrandLogo size={52} />
      </div>
      <h1 className={styles.title}>Hey {firstName}, how can I help?</h1>
      <p className={styles.subtitle}>
        Ask anything, explore code, or pick a starter below to begin a conversation with YuviAI.
      </p>

      <div className={styles.grid}>
        {SUGGESTIONS.map((item) => {
          const Icon = item.icon;
          return (
            <button
              key={item.title}
              type="button"
              className={styles.card}
              onClick={() => onSelectPrompt(item.prompt)}
            >
              <Icon size={18} className={styles.icon} aria-hidden="true" />
              <span className={styles.cardTitle}>{item.title}</span>
              <span className={styles.cardDesc}>{item.desc}</span>
            </button>
          );
        })}
      </div>
    </div>
  );
}
