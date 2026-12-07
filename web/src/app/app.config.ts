import { provideHttpClient, withInterceptors } from '@angular/common/http'
import { ApplicationConfig, provideBrowserGlobalErrorListeners, provideZonelessChangeDetection } from '@angular/core'
import { authInterceptor } from './core/auth'

// Standalone + zoneless: signals drive change detection, no zone.js, no NgModule.
// HttpClient stays on the XHR backend on purpose: withFetch() cannot report upload progress.
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    provideHttpClient(withInterceptors([authInterceptor]))
  ]
}
