import React, { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { api, TokenBundle, saveTokens, loadTokens, clearTokens } from '../lib/apiClient';
import type { LoginRequest, RegisterRequest, TokenResponse } from '../types/auth';

interface AuthContextValue {
  tokens: TokenBundle | null;
  isAuthenticated: boolean;
  register(req: RegisterRequest): Promise<void>;
  login(req: LoginRequest): Promise<void>;
  logout(): Promise<void>;
  fetchMe(): Promise<any>;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

function toEpochSeconds(v: string | number): number {
  return typeof v === 'number' ? v : Math.floor(new Date(v).getTime() / 1000);
}

function decodeSub(token: string): string | null {
  try {
    const [, payload] = token.split('.');
    const json = JSON.parse(atob(payload.replace(/-/g, '+').replace(/_/g, '/')));
    return (json?.sub as string) ?? null;
  } catch {
    return null;
  }
}

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [tokens, setTokens] = useState<TokenBundle | null>(() => loadTokens());

  useEffect(() => {
    if (tokens) saveTokens(tokens);
  }, [tokens]);

  const applyTokens = useCallback((tr: TokenResponse) => {
    const sub = decodeSub(tr.accessToken) || '';
    const next: TokenBundle = {
      accessToken: tr.accessToken,
      refreshToken: tr.refreshToken,
      jwtId: tr.jwtId,
      userId: sub,
      expiresAt: toEpochSeconds(tr.expiresAt)
    };
    setTokens(next);
  }, []);

  const register = useCallback(async (req: RegisterRequest) => {
    const { data } = await api.post<TokenResponse>('/api/auth/register', req);
    applyTokens(data);
  }, [applyTokens]);

  const login = useCallback(async (req: LoginRequest) => {
    const { data } = await api.post<TokenResponse>('/api/auth/login', req);
    applyTokens(data);
  }, [applyTokens]);

  const logout = useCallback(async () => {
    try { await api.post('/api/auth/logout'); } catch {}
    clearTokens();
    setTokens(null);
  }, []);

  const fetchMe = useCallback(async () => {
    const { data } = await api.get('/api/auth/me');
    return data;
  }, []);

  const value = useMemo(() => ({ tokens, isAuthenticated: !!tokens, register, login, logout, fetchMe }), [tokens, register, login, logout, fetchMe]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
};

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used within AuthProvider');
  return ctx;
}
