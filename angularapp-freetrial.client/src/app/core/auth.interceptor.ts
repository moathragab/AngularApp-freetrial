import { HttpErrorResponse, HttpHandlerFn, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { BehaviorSubject, catchError, filter, switchMap, take, throwError } from 'rxjs';
import { HttpClient } from '@angular/common/http';

let isRefreshing = false;
const refreshDone$ = new BehaviorSubject<boolean | null>(null);

const AUTH_BYPASS_PATHS = ['/api/auth/login', '/api/auth/register', '/api/auth/refresh', '/api/auth/logout'];

export const authCredentialsInterceptor: HttpInterceptorFn = (
  req: HttpRequest<unknown>,
  next: HttpHandlerFn
) => {
  const http = inject(HttpClient);
  const authReq = req.clone({ withCredentials: true });

  return next(authReq).pipe(
    catchError((error: unknown) => {
      if (
        error instanceof HttpErrorResponse &&
        error.status === 401 &&
        !AUTH_BYPASS_PATHS.some((path) => authReq.url.includes(path))
      ) {
        return handleUnauthorized(authReq, next, http);
      }

      return throwError(() => error);
    })
  );
};

function handleUnauthorized(
  req: HttpRequest<unknown>,
  next: HttpHandlerFn,
  http: HttpClient
) {
  if (!isRefreshing) {
    isRefreshing = true;
    refreshDone$.next(null);

    return http.post('/api/auth/refresh', null, { withCredentials: true }).pipe(
      switchMap(() => {
        isRefreshing = false;
        refreshDone$.next(true);
        return next(req);
      }),
      catchError((refreshErr) => {
        isRefreshing = false;
        refreshDone$.next(false);
        return throwError(() => refreshErr);
      })
    );
  }

  return refreshDone$.pipe(
    filter((done): done is boolean => done !== null),
    take(1),
    switchMap((succeeded) => {
      if (!succeeded) {
        return throwError(() => new Error('Session expired'));
      }
      return next(req);
    })
  );
}
