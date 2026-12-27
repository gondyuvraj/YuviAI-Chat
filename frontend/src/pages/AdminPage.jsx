import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowLeft, Shield } from 'lucide-react';
import { apiFetch } from '../api/apiClient';
import styles from './AdminPage.module.css';

export function AdminPage() {
  const [stats, setStats] = useState(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let active = true;
    (async () => {
      try {
        const data = await apiFetch('/admin/stats');
        if (active) setStats(data);
      } catch (err) {
        if (active) setError(err.message || 'Could not load admin statistics.');
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => {
      active = false;
    };
  }, []);

  const maxDailyTokens = Math.max(
    1,
    ...(stats?.last7DaysUsage?.map((d) => d.totalTokens) || [1])
  );

  return (
    <div className={styles.page}>
      <div className={styles.container}>
        <div className={styles.header}>
          <Link to="/" className={styles.backLink}>
            <ArrowLeft size={16} />
            <span>Back to chat</span>
          </Link>
        </div>

        <div className={styles.titleRow}>
          <Shield size={22} color="var(--accent)" />
          <h1 className={styles.title}>Admin Dashboard</h1>
        </div>

        {error && <div className={styles.errorBox} role="alert">{error}</div>}
        {loading && <div className={styles.loading}>Loading platform metrics...</div>}

        {stats && (
          <>
            <div className={styles.statsGrid}>
              <div className={styles.statCard}>
                <span className={styles.statLabel}>Total users</span>
                <span className={styles.statValue}>{stats.totalUsers.toLocaleString()}</span>
              </div>
              <div className={styles.statCard}>
                <span className={styles.statLabel}>Conversations</span>
                <span className={styles.statValue}>{stats.totalConversations.toLocaleString()}</span>
              </div>
              <div className={styles.statCard}>
                <span className={styles.statLabel}>Messages</span>
                <span className={styles.statValue}>{stats.totalMessages.toLocaleString()}</span>
              </div>
              <div className={styles.statCard}>
                <span className={styles.statLabel}>Total tokens used</span>
                <span className={styles.statValue}>{stats.totalTokensUsed.toLocaleString()}</span>
                <span className={styles.statSub}>{stats.totalAiRequests.toLocaleString()} AI requests</span>
              </div>
              <div className={styles.statCard}>
                <span className={styles.statLabel}>Feedback</span>
                <span className={styles.statValue}>
                  {stats.positiveFeedbackCount} / {stats.negativeFeedbackCount}
                </span>
                <span className={styles.statSub}>Likes / Dislikes</span>
              </div>
            </div>

            <div className={styles.panel}>
              <h2 className={styles.panelTitle}>Last 7 Days Token Usage</h2>
              <div className={styles.chartRow}>
                {stats.last7DaysUsage.map((day) => {
                  const pct = Math.round((day.totalTokens / maxDailyTokens) * 100);
                  return (
                    <div
                      key={day.date}
                      className={styles.barCol}
                      title={`${day.date}: ${day.totalTokens.toLocaleString()} tokens (${day.requestCount} requests)`}
                    >
                      <div className={styles.barTrack}>
                        <div className={styles.barFill} style={{ height: `${Math.max(pct, day.totalTokens > 0 ? 6 : 0)}%` }} />
                      </div>
                      <span className={styles.barLabel}>{day.date.slice(5)}</span>
                    </div>
                  );
                })}
              </div>
            </div>

            <div className={styles.panel}>
              <h2 className={styles.panelTitle}>Usage by Model</h2>
              <div className={styles.tableWrap}>
                <table className={styles.table}>
                  <thead>
                    <tr>
                      <th>Provider</th>
                      <th>Model</th>
                      <th>Requests</th>
                      <th>Total tokens</th>
                    </tr>
                  </thead>
                  <tbody>
                    {stats.usageByModel.length === 0 ? (
                      <tr><td colSpan={4}>No AI usage recorded yet.</td></tr>
                    ) : (
                      stats.usageByModel.map((row) => (
                        <tr key={`${row.provider}-${row.model}`}>
                          <td>{row.provider}</td>
                          <td>{row.model}</td>
                          <td>{row.requestCount.toLocaleString()}</td>
                          <td>{row.totalTokens.toLocaleString()}</td>
                        </tr>
                      ))
                    )}
                  </tbody>
                </table>
              </div>
            </div>

            <div className={styles.panel}>
              <h2 className={styles.panelTitle}>Recent Users</h2>
              <div className={styles.tableWrap}>
                <table className={styles.table}>
                  <thead>
                    <tr>
                      <th>Name</th>
                      <th>Email</th>
                      <th>Chats</th>
                      <th>Messages</th>
                      <th>Tokens</th>
                    </tr>
                  </thead>
                  <tbody>
                    {stats.recentUsers.map((u) => (
                      <tr key={u.id}>
                        <td>{u.displayName}</td>
                        <td>{u.email}</td>
                        <td>{u.conversationCount}</td>
                        <td>{u.messageCount}</td>
                        <td>{u.totalTokens.toLocaleString()}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          </>
        )}
      </div>
    </div>
  );
}
