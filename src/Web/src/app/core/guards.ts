import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionStore } from './auth/session.store';

/** Telas do mestre só existem no computador anfitrião. */
export const hostGuard: CanActivateFn = () => {
  const session = inject(SessionStore);
  return session.isHost() ? true : inject(Router).createUrlTree(['/entrar']);
};

/** Raiz: o mestre vai às campanhas; os demais, à entrada por código. */
export const startRedirect: CanActivateFn = () => {
  const session = inject(SessionStore);
  return inject(Router).createUrlTree([session.isHost() ? '/mestre' : '/entrar']);
};
