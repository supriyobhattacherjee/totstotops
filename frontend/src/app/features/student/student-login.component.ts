import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { StudentAuthService } from '../../core/services/student-auth.service';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink],
  selector: 'app-student-login',
  template: `
    <main class="auth-page">
      <div class="auth-card">
        <a class="brand" routerLink="/admin">
          <span class="logo">T</span>
          <strong>TotsToTops</strong>
        </a>

        <div class="eyebrow">STUDENT PORTAL</div>
        <h1>Welcome back!</h1>
        <p class="subtitle">Sign in with the username and password shared by your teacher or administrator.</p>

        @if (error()) {
          <div class="alert-error" role="alert">{{ error() }}</div>
        }

        <form (ngSubmit)="submit()" class="auth-form">
          <label>
            Username or Email
            <input
              type="text"
              [(ngModel)]="usernameOrEmail"
              name="usernameOrEmail"
              required
              autocomplete="username"
              placeholder="e.g. aarav.sharma"
            />
          </label>

          <label>
            Password
            <div class="pwd-field">
              <input
                [type]="showPassword() ? 'text' : 'password'"
                [(ngModel)]="password"
                name="password"
                required
                autocomplete="current-password"
                placeholder="Enter your password"
              />
              <button type="button" class="toggle-pwd" (click)="showPassword.set(!showPassword())">
                {{ showPassword() ? 'Hide' : 'Show' }}
              </button>
            </div>
          </label>

          <button type="submit" class="btn-submit" [disabled]="loading()">
            {{ loading() ? 'Signing in…' : 'Sign in' }}
          </button>
        </form>

        <div class="auth-footer">
          <span>First time logging in? You will update your password and profile right after signing in.</span>
          <a routerLink="/admin" class="admin-link">Go to Admin Console →</a>
        </div>
      </div>
    </main>
  `,
  styles: `
    .auth-page { min-height: 100vh; display: grid; place-items: center; padding: 24px; background: radial-gradient(circle at top left, #e6f4f8, #f5f7fb 55%, #eef7f3); }
    .auth-card { width: 100%; max-width: 440px; background: #fff; border: 1px solid #e2eaf2; border-radius: 18px; padding: 34px 32px; box-shadow: 0 20px 50px rgba(16, 43, 70, 0.08); }
    .brand { display: inline-flex; align-items: center; gap: 10px; margin-bottom: 24px; color: #102b46; font-size: 16px; }
    .logo { width: 34px; height: 34px; display: grid; place-items: center; border-radius: 10px; background: #102b46; color: #73cfad; font-weight: 800; font-size: 18px; }
    .eyebrow { font-size: 10px; font-weight: 800; letter-spacing: 1.4px; color: #256b83; margin-bottom: 6px; }
    h1 { margin: 0; font-size: 26px; color: #102b46; }
    .subtitle { margin: 8px 0 22px; font-size: 14px; color: #5b6f84; line-height: 1.5; }
    .alert-error { background: #fdecec; color: #a32626; border: 1px solid #f4c4c4; padding: 10px 12px; border-radius: 8px; font-size: 13px; margin-bottom: 16px; }
    .auth-form { display: grid; gap: 16px; }
    label { display: grid; gap: 6px; font-size: 13px; font-weight: 600; color: #2c435a; }
    input { width: 100%; padding: 11px 12px; border: 1px solid #cdd7e3; border-radius: 10px; font-size: 14px; font-weight: 400; color: #102b46; background: #fbfdff; }
    input:focus { outline: 2px solid #73cfad; border-color: #256b83; }
    .pwd-field { display: flex; gap: 6px; align-items: center; }
    .toggle-pwd { border: 1px solid #cdd7e3; background: #fff; color: #256b83; border-radius: 9px; padding: 10px 12px; font-size: 12px; font-weight: 700; white-space: nowrap; }
    .btn-submit { margin-top: 4px; background: #102b46; color: #fff; border: none; border-radius: 10px; padding: 12px 16px; font-size: 14px; font-weight: 700; }
    .btn-submit:hover { background: #1a4168; }
    .btn-submit:disabled { opacity: 0.6; cursor: not-allowed; }
    .auth-footer { margin-top: 22px; padding-top: 16px; border-top: 1px solid #edf2f7; display: grid; gap: 10px; font-size: 12px; color: #6a7d90; }
    .admin-link { color: #256b83; font-weight: 700; }
  `,
})
export class StudentLoginComponent {
  private readonly auth = inject(StudentAuthService);
  private readonly router = inject(Router);

  usernameOrEmail = '';
  password = '';
  readonly showPassword = signal(false);
  readonly loading = signal(false);
  readonly error = signal('');

  constructor() {
    if (this.auth.isAuthenticated()) {
      void this.router.navigateByUrl(this.auth.mustCompleteOnboarding() ? '/student/onboarding' : '/student');
    }
  }

  submit(): void {
    if (!this.usernameOrEmail.trim() || !this.password) {
      this.error.set('Please enter both your username/email and password.');
      return;
    }

    this.loading.set(true);
    this.error.set('');
    this.auth
      .login({
        usernameOrEmail: this.usernameOrEmail.trim(),
        password: this.password,
      })
      .subscribe({
        next: (res) => {
          this.loading.set(false);
          const nextRoute =
            res.student.mustChangePassword || !res.student.onboardingCompleted
              ? '/student/onboarding'
              : '/student';
          void this.router.navigateByUrl(nextRoute);
        },
        error: (err) => {
          this.loading.set(false);
          this.error.set(err?.error?.detail || 'Invalid username/email or password.');
        },
      });
  }
}
