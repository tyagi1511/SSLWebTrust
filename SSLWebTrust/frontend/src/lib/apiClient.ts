import axios from 'axios';

const baseURL = import.meta.env.VITE_API_BASE_URL;

export const api = axios.create({
  baseURL,
  withCredentials: false
});

export type TokenBundle = {
  accessToken: string;
  refreshToken: string;
  expiresAt: number; // epoch seconds
  jwtId: string;
  userId: string;
};

export function saveTokens(t: TokenBundle) {
  localStorage.setItem('auth.tokens', JSON.stringify(t));
}

export function loadTokens(): TokenBundle | null {
  const raw = localStorage.getItem('auth.tokens');
  if (!raw) return null;
  try {
    return JSON.parse(raw) as TokenBundle;
  } catch {
    return null;
  }
}

export function clearTokens() {
  localStorage.removeItem('auth.tokens');
}

function decodeJwtSub(token: string): string | null {
  try {
    const [, payload] = token.split('.');
    const json = JSON.parse(atob(payload.replace(/-/g, '+').replace(/_/g, '/')));
    return (json?.sub as string) ?? null;
  } catch {
    return null;
  }
}

let isRefreshing = false;
let pending: Array<(ok: boolean) => void> = [];

api.interceptors.request.use((config) => {
  const t = loadTokens();
  if (t?.accessToken) {
    config.headers = config.headers || {};
    (config.headers as any).Authorization = `Bearer ${t.accessToken}`;
  }
  return config;
});

api.interceptors.response.use(
  (res) => res,
  async (error) => {
    const { response, config } = error || {};
    if (response?.status === 401 && !config.__isRetryRequest) {
      if (isRefreshing) {
        await new Promise<boolean>((resolve) => pending.push(resolve));
      } else {
        isRefreshing = true;
        const t = loadTokens();
        try {
          if (t) {
            const r = await api.post('/api/auth/refresh', {
              userId: t.userId,
              refreshToken: t.refreshToken
            });
            const { accessToken, refreshToken, expiresAt, jwtId } = r.data;
            const sub = decodeJwtSub(accessToken) || t.userId;
            const next: TokenBundle = {
              accessToken,
              refreshToken,
              jwtId,
              userId: sub,
              expiresAt: typeof expiresAt === 'number' ? expiresAt : Math.floor(new Date(expiresAt).getTime() / 1000)
            };
            saveTokens(next);
            pending.forEach((p) => p(true));
          } else {
            pending.forEach((p) => p(false));
          }
        } catch {
          clearTokens();
          pending.forEach((p) => p(false));
        } finally {
          pending = [];
          isRefreshing = false;
        }
      }
      config.__isRetryRequest = true;
      const t2 = loadTokens();
      if (t2?.accessToken) {
        config.headers = config.headers || {};
        (config.headers as any).Authorization = `Bearer ${t2.accessToken}`;
        return api(config);
      }
    }
    return Promise.reject(error);
  }
);

export function authHeaders() {
  const t = loadTokens();
  return t?.accessToken ? { Authorization: `Bearer ${t.accessToken}` } : {};
}
