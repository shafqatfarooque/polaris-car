import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withXhr, withInterceptors } from '@angular/common/http';
import { requestTimeout } from './core/http/request-timeout';
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(withXhr(), withInterceptors([requestTimeout])),
  ],
};
