import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { SessionStore } from './session.store';

const PUBLIC = ['/api/health', '/api/anfitriao/sessao', '/api/identidades/token'];

function withToken(request: HttpRequest<unknown>, token: string | null): HttpRequest<unknown> {
  return token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request;
}

/** Anexa o token de identidade e, diante de um 401, renova a sessão uma única vez. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api/') || PUBLIC.some((p) => request.url.startsWith(p)) || request.headers.has('Authorization')) {
    return next(request);
  }

  const session = inject(SessionStore);
  return next(withToken(request, session.currentToken())).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401) {
        return throwError(() => error);
      }
      return from(session.refreshIdentity()).pipe(
        switchMap((fresh) => (fresh ? next(withToken(request, fresh.accessToken)) : throwError(() => error))),
      );
    }),
  );
};
