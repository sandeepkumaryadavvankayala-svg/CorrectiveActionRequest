import { computed, inject, Injectable, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, catchError, finalize, of, shareReplay, tap, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AuthSession,
  AuthenticationResponse,
  LoginRequest,
  RegisterRequest,
} from './auth.models';

const SESSION_STORAGE_KEY = 'car-management.auth-session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly sessionState = signal<AuthenticationResponse | null>(this.restoreSession());
  private refreshRequest: Observable<AuthenticationResponse> | null = null;

  readonly session = this.sessionState.asReadonly();
  readonly user = computed(() => this.sessionState()?.user ?? null);
  readonly isAuthenticated = computed(() => this.sessionState() !== null);

  accessToken(): string | null {
    return this.sessionState()?.accessToken ?? null;
  }

  login(request: LoginRequest): Observable<AuthenticationResponse> {
    return this.http
      .post<AuthenticationResponse>(`${environment.authApiUrl}/login`, request)
      .pipe(tap((response) => this.saveSession(response)));
  }

  register(request: RegisterRequest): Observable<AuthenticationResponse> {
    return this.http
      .post<AuthenticationResponse>(`${environment.authApiUrl}/register`, request)
      .pipe(tap((response) => this.saveSession(response)));
  }

  refresh(): Observable<AuthenticationResponse> {
    if (this.refreshRequest) {
      return this.refreshRequest;
    }

    const refreshToken = this.sessionState()?.refreshToken;
    if (!refreshToken) {
      return throwError(() => new Error('No active refresh token is available.'));
    }

    this.refreshRequest = this.http
      .post<AuthenticationResponse>(`${environment.authApiUrl}/refresh`, { refreshToken })
      .pipe(
        tap((response) => this.saveSession(response)),
        catchError((error: unknown) => {
          this.clearLocalSession();
          return throwError(() => error);
        }),
        finalize(() => {
          this.refreshRequest = null;
        }),
        shareReplay({ bufferSize: 1, refCount: false }),
      );

    return this.refreshRequest;
  }

  ensureFreshSession(): Observable<AuthenticationResponse> {
    const session = this.sessionState();
    if (!session) {
      return throwError(() => new Error('No active session is available.'));
    }

    const expiresAt = Date.parse(session.accessTokenExpiresAt);
    if (Number.isFinite(expiresAt) && expiresAt > Date.now() + 60_000) {
      return of(session);
    }

    return this.refresh();
  }

  getSessions(): Observable<AuthSession[]> {
    return this.http.get<AuthSession[]>(`${environment.authApiUrl}/sessions`);
  }

  logout(): Observable<void> {
    const session = this.sessionState();
    if (!session) {
      this.clearLocalSession();
      return of(void 0);
    }

    return this.http
      .delete<void>(`${environment.authApiUrl}/sessions/${session.sessionId}`)
      .pipe(
        tap(() => this.clearLocalSession()),
        catchError((error: unknown) => {
          this.clearLocalSession();
          return throwError(() => error);
        }),
      );
  }

  clearLocalSession(): void {
    sessionStorage.removeItem(SESSION_STORAGE_KEY);
    this.sessionState.set(null);
  }

  private saveSession(session: AuthenticationResponse): void {
    sessionStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
    this.sessionState.set(session);
  }

  private restoreSession(): AuthenticationResponse | null {
    const stored = sessionStorage.getItem(SESSION_STORAGE_KEY);
    if (!stored) {
      return null;
    }

    try {
      const session: unknown = JSON.parse(stored);
      if (isAuthenticationResponse(session)) {
        return session;
      }
    } catch {
      sessionStorage.removeItem(SESSION_STORAGE_KEY);
      return null;
    }

    sessionStorage.removeItem(SESSION_STORAGE_KEY);
    return null;
  }
}

function isAuthenticationResponse(value: unknown): value is AuthenticationResponse {
  if (typeof value !== 'object' || value === null) {
    return false;
  }

  const session = value as Record<string, unknown>;
  return (
    typeof session['accessToken'] === 'string' &&
    typeof session['accessTokenExpiresAt'] === 'string' &&
    typeof session['refreshToken'] === 'string' &&
    typeof session['sessionId'] === 'string' &&
    typeof session['user'] === 'object' &&
    session['user'] !== null
  );
}
