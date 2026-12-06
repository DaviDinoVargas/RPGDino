import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter, withComponentInputBinding, withInMemoryScrolling } from '@angular/router';
import { routes } from './app.routes';
import { authInterceptor } from './core/auth/auth.interceptor';
import { SessionStore } from './core/auth/session.store';
import { BrandStore } from './core/brand.store';
import { PreferencesStore } from './core/preferences/preferences.store';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(withFetch(), withInterceptors([authInterceptor])),
    provideRouter(routes, withComponentInputBinding(), withInMemoryScrolling({ scrollPositionRestoration: 'top' })),
    provideAppInitializer(() => {
      // inject() só vale de forma síncrona: resolve tudo antes do primeiro await.
      const preferences = inject(PreferencesStore);
      const session = inject(SessionStore);
      const brand = inject(BrandStore);
      return preferences.load().then(() => Promise.all([session.initialize(), brand.load()]));
    }),
  ],
};
