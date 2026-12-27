import { createContext, useCallback, useContext, useEffect, useState } from 'react';
import {
  apiFetch,
  refreshSession,
  setAccessToken,
  setOnAuthLost,
} from '../api/apiClient';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null);
  const [initializing, setInitializing] = useState(true);

  useEffect(() => {
    setOnAuthLost(() => {
      setAccessToken(null);
      setUser(null);
    });

    let active = true;
    (async () => {
      const session = await refreshSession();
      if (active && session?.user) {
        setUser(session.user);
      }
      if (active) {
        setInitializing(false);
      }
    })();

    return () => {
      active = false;
      setOnAuthLost(null);
    };
  }, []);

  const login = useCallback(async (email, password) => {
    const data = await apiFetch('/auth/login', {
      method: 'POST',
      body: { email, password },
    });
    setAccessToken(data.accessToken);
    setUser(data.user);
    return data.user;
  }, []);

  const register = useCallback(async (displayName, email, password) => {
    const data = await apiFetch('/auth/register', {
      method: 'POST',
      body: { displayName, email, password },
    });
    setAccessToken(data.accessToken);
    setUser(data.user);
    return data.user;
  }, []);

  const logout = useCallback(async () => {
    try {
      await apiFetch('/auth/logout', { method: 'POST', includeCsrf: true }, false);
    } catch {
      // Clear local session regardless of network errors
    } finally {
      setAccessToken(null);
      setUser(null);
    }
  }, []);

  const updateProfile = useCallback(async (displayName, customInstructions) => {
    const updated = await apiFetch('/users/me', {
      method: 'PATCH',
      body: { displayName, customInstructions },
    });
    setUser(updated);
    return updated;
  }, []);

  const changePassword = useCallback(async (currentPassword, newPassword) => {
    await apiFetch('/users/me/password', {
      method: 'POST',
      body: { currentPassword, newPassword },
    });
  }, []);

  const isAdmin = Boolean(user?.roles?.includes('Admin'));

  return (
    <AuthContext.Provider
      value={{
        user,
        isAuthenticated: Boolean(user),
        isAdmin,
        initializing,
        login,
        register,
        logout,
        updateProfile,
        changePassword,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error('useAuth must be used within AuthProvider');
  }
  return ctx;
}
