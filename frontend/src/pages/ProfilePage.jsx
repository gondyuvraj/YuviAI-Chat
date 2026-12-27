import { useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowLeft } from 'lucide-react';
import { useAuth } from '../context/AuthContext';
import styles from './ProfilePage.module.css';

export function ProfilePage() {
  const { user, updateProfile, changePassword } = useAuth();

  const [displayName, setDisplayName] = useState(user?.displayName || '');
  const [customInstructions, setCustomInstructions] = useState(user?.customInstructions || '');
  const [profileStatus, setProfileStatus] = useState({ type: '', message: '' });
  const [savingProfile, setSavingProfile] = useState(false);

  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [pwStatus, setPwStatus] = useState({ type: '', message: '' });
  const [savingPw, setSavingPw] = useState(false);

  const handleSaveProfile = async (e) => {
    e.preventDefault();
    setProfileStatus({ type: '', message: '' });
    setSavingProfile(true);
    try {
      await updateProfile(displayName, customInstructions);
      setProfileStatus({ type: 'success', message: 'Profile and custom instructions saved.' });
    } catch (err) {
      setProfileStatus({ type: 'error', message: err.message || 'Could not update profile.' });
    } finally {
      setSavingProfile(false);
    }
  };

  const handleChangePassword = async (e) => {
    e.preventDefault();
    setPwStatus({ type: '', message: '' });
    setSavingPw(true);
    try {
      await changePassword(currentPassword, newPassword);
      setCurrentPassword('');
      setNewPassword('');
      setPwStatus({ type: 'success', message: 'Password updated successfully.' });
    } catch (err) {
      setPwStatus({ type: 'error', message: err.message || 'Could not change password.' });
    } finally {
      setSavingPw(false);
    }
  };

  return (
    <div className={styles.page}>
      <div className={styles.container}>
        <div className={styles.topBar}>
          <Link to="/" className={styles.backLink}>
            <ArrowLeft size={16} />
            <span>Back to chat</span>
          </Link>
        </div>

        <h1 className={styles.heading}>Profile &amp; Preferences</h1>

        <form className={styles.card} onSubmit={handleSaveProfile}>
          <h2 className={styles.cardTitle}>Account &amp; Custom AI Instructions</h2>
          <p className={styles.cardDesc}>
            Tell YuviAI how you prefer answers (for example, tone, language, or coding stack).
          </p>

          <div className={styles.field}>
            <label htmlFor="profileEmail" className={styles.label}>Email</label>
            <input
              id="profileEmail"
              type="email"
              className={styles.input}
              value={user?.email || ''}
              disabled
            />
          </div>

          <div className={styles.field}>
            <label htmlFor="displayName" className={styles.label}>Display name</label>
            <input
              id="displayName"
              type="text"
              required
              minLength={2}
              className={styles.input}
              value={displayName}
              onChange={(e) => setDisplayName(e.target.value)}
            />
          </div>

          <div className={styles.field}>
            <label htmlFor="customInstructions" className={styles.label}>Custom instructions</label>
            <textarea
              id="customInstructions"
              className={styles.textarea}
              maxLength={4000}
              placeholder="e.g., Explain concepts simply with C# and React examples."
              value={customInstructions}
              onChange={(e) => setCustomInstructions(e.target.value)}
            />
          </div>

          {profileStatus.message && (
            <span className={profileStatus.type === 'success' ? styles.successMsg : styles.errorMsg}>
              {profileStatus.message}
            </span>
          )}

          <button type="submit" className={styles.primaryBtn} disabled={savingProfile}>
            {savingProfile ? 'Saving...' : 'Save changes'}
          </button>
        </form>

        <form className={styles.card} onSubmit={handleChangePassword}>
          <h2 className={styles.cardTitle}>Change password</h2>
          <p className={styles.cardDesc}>
            Changing your password signs out any other active sessions.
          </p>

          <div className={styles.field}>
            <label htmlFor="currentPassword" className={styles.label}>Current password</label>
            <input
              id="currentPassword"
              type="password"
              required
              autoComplete="current-password"
              className={styles.input}
              value={currentPassword}
              onChange={(e) => setCurrentPassword(e.target.value)}
            />
          </div>

          <div className={styles.field}>
            <label htmlFor="newPassword" className={styles.label}>New password</label>
            <input
              id="newPassword"
              type="password"
              required
              minLength={8}
              autoComplete="new-password"
              className={styles.input}
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
            />
          </div>

          {pwStatus.message && (
            <span className={pwStatus.type === 'success' ? styles.successMsg : styles.errorMsg}>
              {pwStatus.message}
            </span>
          )}

          <button type="submit" className={styles.primaryBtn} disabled={savingPw}>
            {savingPw ? 'Updating...' : 'Update password'}
          </button>
        </form>
      </div>
    </div>
  );
}
