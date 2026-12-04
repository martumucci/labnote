// The Auth API's contracts (backend: Labnote.Application/Features/Authentication/Dtos).

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  email: string;
  password: string;
}

export interface User {
  id: string;
  email: string;
}

export interface AuthResponse {
  accessToken: string;
  /** ISO 8601 instant after which the APIs reject the access token. */
  expiresAt: string;
  user: User;
}
