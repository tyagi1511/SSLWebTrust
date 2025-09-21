export interface TokenResponse {
  accessToken: string;
  refreshToken: string;
  expiresAt: string | number;
  jwtId: string;
}

export interface RegisterRequest {
  email: string;
  password: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}
