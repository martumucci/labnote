import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { routes } from './app.routes';
import { csrfInterceptor, unauthorizedInterceptor } from './core/auth/auth.interceptors';
import { AuthStore } from './core/auth/auth.store';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(withInterceptors([csrfInterceptor, unauthorizedInterceptor])),
    // The session is a cookie scripts cannot read: ask the API whether there is one before the
    // first page is chosen.
    provideAppInitializer(() => inject(AuthStore).restore()),
  ],
};
