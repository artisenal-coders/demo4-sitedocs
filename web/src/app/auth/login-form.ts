import { HttpErrorResponse } from '@angular/common/http'
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core'
import { FormsModule } from '@angular/forms'
import { AuthService } from '../core/auth'
import { errorMessage } from '../core/format'
import { Icon } from '../ui/icon'

/** Sign-in form. Validates on submit; keeps the username after an error; error text is tied to the inputs. */
@Component({
  selector: 'app-login-form',
  imports: [FormsModule, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main id="main" class="login">
      <form class="login-card" (ngSubmit)="submit()" novalidate>
        <h1>Sign in</h1>
        <p class="hint">Use the demo account you were given.</p>

        <div class="field">
          <label for="login-user">Username</label>
          <input id="login-user" name="username" autocomplete="username" required [(ngModel)]="username"
                 [attr.aria-invalid]="error() ? true : null" [attr.aria-describedby]="error() ? 'login-error' : null" />
        </div>
        <div class="field">
          <label for="login-password">Password</label>
          <input id="login-password" name="password" type="password" autocomplete="current-password" required
                 [(ngModel)]="password"
                 [attr.aria-invalid]="error() ? true : null" [attr.aria-describedby]="error() ? 'login-error' : null" />
        </div>

        <p id="login-error" class="login-error" aria-live="polite">
          @if (error(); as e) { <span class="error"><app-icon name="alert" [size]="16" /> {{ e }}</span> }
        </p>

        <button type="submit" class="btn btn-primary btn-block" [disabled]="busy()">
          {{ busy() ? 'Signing in…' : 'Sign in' }}
        </button>
      </form>
    </main>
  `
})
export class LoginForm {
  private readonly auth = inject(AuthService)

  protected username = ''
  protected password = ''
  protected readonly busy = signal(false)
  protected readonly error = signal<string | null>(null)

  protected submit(): void {
    if (!this.username.trim() || !this.password) {
      this.error.set('Enter your username and password.')
      return
    }
    this.busy.set(true)
    this.error.set(null)
    this.auth.login(this.username.trim(), this.password).subscribe({
      error: (e: unknown) => {
        this.busy.set(false)
        this.password = ''
        this.error.set(
          e instanceof HttpErrorResponse && e.status === 429
            ? 'Too many attempts. Wait a minute, then try again.'
            : errorMessage(e)
        )
      }
    })
  }
}
