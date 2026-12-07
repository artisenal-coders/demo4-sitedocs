import { ChangeDetectionStrategy, Component, inject, OnInit } from '@angular/core'
import { LoginForm } from './auth/login-form'
import { AuthService } from './core/auth'
import { DocumentsPage } from './documents/documents-page'
import { Icon } from './ui/icon'

/** App shell: brand bar, then the login form or the document register. */
@Component({
  selector: 'app-root',
  imports: [Icon, LoginForm, DocumentsPage],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <a class="skip-link" href="#main">Skip to content</a>

    <header class="topbar">
      <span class="wordmark">SITEDOCS</span>
      <span class="topbar-spacer"></span>
      <span class="org">Demo Corp</span>
      @if (auth.username(); as user) {
        <span class="topbar-user">{{ user }}</span>
        <button type="button" class="topbar-btn" (click)="auth.logout()">
          <app-icon name="log-out" [size]="16" /> Sign out
        </button>
      }
    </header>

    @switch (auth.state()) {
      @case ('signed-in') { <app-documents-page /> }
      @case ('signed-out') { <app-login-form /> }
      @default { <p class="status-line hint shell-pad" aria-live="polite">Loading…</p> }
    }
  `
})
export class App implements OnInit {
  protected readonly auth = inject(AuthService)

  ngOnInit(): void {
    this.auth.check()
  }
}
