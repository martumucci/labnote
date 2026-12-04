import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { AuthResponse, LoginRequest, RegisterRequest, User } from './auth.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);

  /** Registers the user and starts their session: the answer sets the session cookie. */
  register(request: RegisterRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>('/api/auth/register', request);
  }

  /** Starts a session: the answer sets the session cookie. */
  login(request: LoginRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>('/api/auth/login', request);
  }

  /** Ends the session by having the API delete the session cookie. */
  logout(): Observable<void> {
    return this.http.post<void>('/api/auth/logout', null);
  }

  /** The user the browser's session belongs to, or a 401 when it holds none. */
  getCurrentUser(): Observable<User> {
    return this.http.get<User>('/api/auth/me');
  }
}
