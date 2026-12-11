import { createContext, useContext, useState } from 'react';
import { authApi, clearAuth, getAuth, saveAuth } from './api';

const AuthContext = createContext(null);

// Reads the saved login, ignoring it if the token has already expired.
function loadInitialAuth() {
  const saved = getAuth();
  if (saved?.token && new Date(saved.expiresAt) > new Date()) return saved;
  clearAuth();
  return null;
}

export function AuthProvider({ children }) {
  const [auth, setAuth] = useState(loadInitialAuth);

  async function login(email, password) {
    const result = await authApi.login(email, password); // { token, expiresAt, user }
    saveAuth(result);
    setAuth(result);
  }

  async function register(name, email, password) {
    await authApi.register(name, email, password);
    await login(email, password);
  }

  // Logout = clear the stored auth state.
  function logout() {
    clearAuth();
    setAuth(null);
  }

  const value = {
    user: auth?.user ?? null,
    isAdmin: auth?.user?.role === 'Admin',
    login,
    register,
    logout,
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  return useContext(AuthContext);
}
