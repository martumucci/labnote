// The Auth API's contracts (backend: Labnote.Auth.Application/Features/Authentication/Dtos).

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

/**
 * Who signed in and when their session ends. The access token is not part of it: the API keeps it
 * in a cookie that scripts cannot read, and the browser sends it with every request by itself.
 */
export interface AuthResponse {
  /** ISO 8601 instant at which the session cookie and its token expire. */
  expiresAt: string;
  user: User;
}
