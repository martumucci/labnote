import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { routes } from './app.routes';
import { authTokenInterceptor, unauthorizedInterceptor } from './core/auth/auth.interceptors';
import { AuthStore } from './core/auth/auth.store';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    // Order matters: unauthorizedInterceptor inspects the token authTokenInterceptor attached.
    provideHttpClient(withInterceptors([authTokenInterceptor, unauthorizedInterceptor])),
    // A session restored from sessionStorage holds only the token: ask the API whose it is.
    provideAppInitializer(() => {
      const authStore = inject(AuthStore);

      if (authStore.isAuthenticated()) {
        authStore.loadCurrentUser();
      }
    }),
  ],
};
