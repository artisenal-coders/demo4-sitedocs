import { HttpClient, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http'
import { computed, inject, Injectable, signal } from '@angular/core'
import { catchError, Observable, of, tap, throwError } from 'rxjs'

export type AuthState = 'checking' | 'signed-in' | 'signed-out'

interface Session {
  username: string
}

/**
 * Session state. The server holds the truth in an HttpOnly cookie that JS cannot read,
 * so the app asks /api/auth/session on load and trusts any later 401.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  static readonly BASE = '/api/auth'

  private readonly http = inject(HttpClient)
  private readonly user = signal<string | null | undefined>(undefined) // undefined = not known yet

  readonly username = computed(() => this.user() ?? null)
  readonly state = computed<AuthState>(() => {
    const u = this.user()
    if (u === undefined) return 'checking'
    return u === null ? 'signed-out' : 'signed-in'
  })

  check(): void {
    this.http
      .get<Session>(`${AuthService.BASE}/session`)
      .pipe(catchError(() => of(null)))
      .subscribe((s) => this.user.set(s?.username ?? null))
  }

  login(username: string, password: string): Observable<Session> {
    return this.http
      .post<Session>(`${AuthService.BASE}/login`, { username, password })
      .pipe(tap((s) => this.user.set(s.username)))
  }

  logout(): void {
    this.http
      .post<void>(`${AuthService.BASE}/logout`, null)
      .pipe(catchError(() => of(null)))
      .subscribe(() => this.user.set(null))
  }

  /** Called when any data request comes back 401 (cookie expired or server restarted). */
  sessionEnded(): void {
    this.user.set(null)
  }
}

/** Any 401 outside /api/auth means the session is gone: show the login form. */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService) // injection context exists here, not inside catchError
  return next(req).pipe(
    catchError((err: unknown) => {
      if (err instanceof HttpErrorResponse && err.status === 401 && !req.url.startsWith(AuthService.BASE)) {
        auth.sessionEnded()
      }
      return throwError(() => err)
    })
  )
}
