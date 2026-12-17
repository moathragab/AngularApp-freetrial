import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { catchError, of, retry, tap, timer } from 'rxjs';
import { AuthUser, GoogleConfig } from './api.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);

  readonly user = signal<AuthUser | null>(null);
  readonly isLoggedIn = computed(() => this.user() !== null);
  readonly isAdmin = computed(() => this.user()?.role === 'Admin');

  loadCurrentUser() {
    return this.http.get<AuthUser>('/api/auth/me').pipe(
      retry({
        count: 8,
        delay: (err) => {
          if (err instanceof HttpErrorResponse && (err.status === 0 || err.status === 502 || err.status === 504)) {
            return timer(2000);
          }
          throw err;
        },
      }),
      tap((u) => this.user.set(u)),
      catchError(() => {
        this.user.set(null);
        return of(null);
      })
    );
  }

  register(email: string, fullName: string, password: string) {
    return this.http
      .post<AuthUser>('/api/auth/register', { email, fullName, password })
      .pipe(tap((u) => this.user.set(u)));
  }

  login(email: string, password: string) {
    return this.http
      .post<AuthUser>('/api/auth/login', { email, password })
      .pipe(tap((u) => this.user.set(u)));
  }

  getGoogleConfig() {
    return this.http.get<GoogleConfig>('/api/auth/google-config');
  }

  loginWithGoogle(idToken: string) {
    return this.http
      .post<AuthUser>('/api/auth/google', { idToken })
      .pipe(tap((u) => this.user.set(u)));
  }

  logout() {
    return this.http.post('/api/auth/logout', null).pipe(tap(() => this.user.set(null)));
  }
}
