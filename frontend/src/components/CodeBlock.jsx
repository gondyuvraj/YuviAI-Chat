import { useMemo, useState } from 'react';
import { Check, Copy } from 'lucide-react';
import { Prism as SyntaxHighlighter } from 'react-syntax-highlighter';
import { oneDark, oneLight } from 'react-syntax-highlighter/dist/esm/styles/prism';
import { useTheme } from '../context/ThemeContext';
import styles from './CodeBlock.module.css';

function stripPrismShadowsAndBg(baseTheme) {
  const cleaned = {};
  for (const [key, value] of Object.entries(baseTheme)) {
    cleaned[key] = value && typeof value === 'object'
      ? {
          ...value,
          background: 'transparent',
          backgroundColor: 'transparent',
          textShadow: 'none',
          boxShadow: 'none',
        }
      : value;
  }
  return cleaned;
}

export function CodeBlock({ language, code }) {
  const { theme } = useTheme();
  const [copied, setCopied] = useState(false);

  const cleanTheme = useMemo(
    () => stripPrismShadowsAndBg(theme === 'dark' ? oneDark : oneLight),
    [theme]
  );

  const handleCopy = async () => {
    try {
      await navigator.clipboard.writeText(code);
      setCopied(true);
      setTimeout(() => setCopied(false), 1800);
    } catch {
      // Clipboard API may be unavailable in insecure contexts
    }
  };

  return (
    <div className={styles.wrapper}>
      <div className={styles.header}>
        <span className={styles.lang}>{language || 'code'}</span>
        <button
          type="button"
          className={styles.copyBtn}
          onClick={handleCopy}
          aria-label="Copy code"
        >
          {copied ? <Check size={14} /> : <Copy size={14} />}
          <span>{copied ? 'Copied' : 'Copy'}</span>
        </button>
      </div>
      <div className={styles.codeArea}>
        <SyntaxHighlighter
          language={language || 'text'}
          style={cleanTheme}
          customStyle={{
            margin: 0,
            padding: '14px 16px',
            fontSize: '13.5px',
            lineHeight: 1.68,
            background: 'transparent',
            textShadow: 'none',
            fontFamily: 'var(--font-mono)',
          }}
          codeTagProps={{
            style: {
              background: 'transparent',
              textShadow: 'none',
              fontFamily: 'var(--font-mono)',
              fontSize: '13.5px',
              lineHeight: 1.68,
            },
          }}
          wrapLongLines
        >
          {code}
        </SyntaxHighlighter>
      </div>
    </div>
  );
}
