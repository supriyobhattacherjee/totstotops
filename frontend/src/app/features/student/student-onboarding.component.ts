import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Gender } from '../../core/models/application-dtos';
import { StudentAuthService } from '../../core/services/student-auth.service';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule],
  selector: 'app-student-onboarding',
  template: `
    <main class="onboarding-page">
      <div class="onboarding-card">
        <header class="head">
          <div>
            <div class="eyebrow">FIRST-TIME SETUP</div>
            <h1>Hi {{ auth.student()?.fullName || 'Student' }}!</h1>
            <p>Before you start practicing, please set your own password and update your profile details.</p>
          </div>
          <button type="button" class="signout-btn" (click)="signOut()">Sign out</button>
        </header>

        @if (error()) {
          <div class="alert-error" role="alert">{{ error() }}</div>
        }

        <form (ngSubmit)="submit()" class="onboarding-form">
          <section class="section-box">
            <h2>1. Change your password</h2>
            <p class="section-hint">Replace the temporary password given by your admin with a new password you will remember.</p>
            <div class="grid">
              <label class="full">
                Current Temporary Password *
                <input
                  [type]="showPasswords() ? 'text' : 'password'"
                  [(ngModel)]="currentPassword"
                  name="currentPassword"
                  required
                  autocomplete="current-password"
                  placeholder="Enter temporary password"
                />
              </label>
              <label>
                New Password * <span class="hint">(min 8 chars)</span>
                <input
                  [type]="showPasswords() ? 'text' : 'password'"
                  [(ngModel)]="newPassword"
                  name="newPassword"
                  required
                  minlength="8"
                  autocomplete="new-password"
                  placeholder="Create a new password"
                />
              </label>
              <label>
                Confirm New Password *
                <input
                  [type]="showPasswords() ? 'text' : 'password'"
                  [(ngModel)]="confirmNewPassword"
                  name="confirmNewPassword"
                  required
                  autocomplete="new-password"
                  placeholder="Re-enter new password"
                />
              </label>
            </div>
            <label class="show-toggle">
              <input type="checkbox" [ngModel]="showPasswords()" (ngModelChange)="showPasswords.set($event)" name="showPasswords" />
              Show passwords
            </label>
          </section>

          <section class="section-box">
            <h2>2. Update your details</h2>
            <p class="section-hint">Add your contact phone number, gender, and optional parent/address details.</p>
            <div class="grid">
              <label>
                Phone Number *
                <input
                  type="tel"
                  [(ngModel)]="phoneNumber"
                  name="phoneNumber"
                  required
                  placeholder="e.g. +91 9876543210"
                />
              </label>
              <label>
                Gender *
                <select [(ngModel)]="gender" name="gender" required>
                  <option [ngValue]="0" disabled>Select gender…</option>
                  <option [ngValue]="1">Male</option>
                  <option [ngValue]="2">Female</option>
                  <option [ngValue]="3">Other</option>
                  <option [ngValue]="4">Prefer not to say</option>
                </select>
              </label>
              <label>
                Date of Birth <span class="hint">(optional)</span>
                <input type="date" [(ngModel)]="dateOfBirth" name="dateOfBirth" />
              </label>
              <label>
                Parent / Guardian Name <span class="hint">(optional)</span>
                <input type="text" [(ngModel)]="parentName" name="parentName" placeholder="e.g. Priya Sharma" />
              </label>
              <label class="full">
                Address <span class="hint">(optional)</span>
                <input type="text" [(ngModel)]="address" name="address" placeholder="City / locality" />
              </label>
            </div>
          </section>

          <button type="submit" class="btn-submit" [disabled]="saving()">
            {{ saving() ? 'Saving your profile…' : 'Save & Start Practicing →' }}
          </button>
        </form>
      </div>
    </main>
  `,
  styles: `
    .onboarding-page { min-height: 100vh; display: grid; place-items: center; padding: 28px 18px; background: radial-gradient(circle at top right, #e6f6ef, #f5f7fb 55%, #eaf2fa); }
    .onboarding-card { width: 100%; max-width: 680px; background: #fff; border: 1px solid #e2eaf2; border-radius: 18px; padding: 30px 32px; box-shadow: 0 22px 54px rgba(16, 43, 70, 0.08); }
    .head { display: flex; justify-content: space-between; align-items: flex-start; gap: 16px; margin-bottom: 20px; }
    .eyebrow { font-size: 10px; font-weight: 800; letter-spacing: 1.4px; color: #1f7a5a; margin-bottom: 6px; }
    h1 { margin: 0; font-size: 26px; color: #102b46; }
    .head p { margin: 6px 0 0; font-size: 14px; color: #5b6f84; }
    .signout-btn { border: 1px solid #cdd7e3; background: #fff; color: #475569; padding: 7px 12px; border-radius: 8px; font-size: 12px; font-weight: 600; white-space: nowrap; }
    .alert-error { background: #fdecec; color: #a32626; border: 1px solid #f4c4c4; padding: 11px 13px; border-radius: 8px; font-size: 13px; margin-bottom: 16px; }
    .onboarding-form { display: grid; gap: 18px; }
    .section-box { background: #f8fafc; border: 1px solid #e6edf5; border-radius: 12px; padding: 18px; }
    .section-box h2 { margin: 0; font-size: 16px; color: #102b46; }
    .section-hint { margin: 4px 0 14px; font-size: 12px; color: #64748b; }
    .grid { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }
    .grid label { display: grid; gap: 5px; font-size: 12px; font-weight: 600; color: #2c435a; }
    .grid .full { grid-column: 1 / -1; }
    .grid input, .grid select { padding: 10px 11px; border: 1px solid #cdd7e3; border-radius: 8px; font-size: 13px; font-weight: 400; color: #102b46; background: #fff; }
    .hint { font-weight: 400; color: #7c8fa6; }
    .show-toggle { display: inline-flex; align-items: center; gap: 7px; margin-top: 10px; font-size: 12px; color: #475569; cursor: pointer; }
    .btn-submit { background: #102b46; color: #fff; border: none; border-radius: 10px; padding: 13px 18px; font-size: 14px; font-weight: 700; }
    .btn-submit:hover { background: #1a4168; }
    .btn-submit:disabled { opacity: 0.6; cursor: not-allowed; }
    @media (max-width: 600px) {
      .onboarding-card { padding: 22px 18px; }
      .grid { grid-template-columns: 1fr; }
      .head { flex-direction: column; }
    }
  `,
})
export class StudentOnboardingComponent {
  readonly auth = inject(StudentAuthService);
  private readonly router = inject(Router);

  currentPassword = '';
  newPassword = '';
  confirmNewPassword = '';
  phoneNumber = this.auth.student()?.phoneNumber ?? '';
  gender: Gender = this.auth.student()?.gender ?? Gender.Unspecified;
  dateOfBirth = this.auth.student()?.dateOfBirth ?? '';
  parentName = this.auth.student()?.parentName ?? '';
  address = this.auth.student()?.address ?? '';

  readonly showPasswords = signal(false);
  readonly saving = signal(false);
  readonly error = signal('');

  submit(): void {
    if (!this.currentPassword || !this.newPassword || !this.confirmNewPassword) {
      this.error.set('Please fill in all password fields.');
      return;
    }
    if (this.newPassword.length < 8) {
      this.error.set('New password must be at least 8 characters.');
      return;
    }
    if (this.newPassword !== this.confirmNewPassword) {
      this.error.set('New password and confirmation do not match.');
      return;
    }
    if (this.newPassword === this.currentPassword) {
      this.error.set('New password must be different from your temporary password.');
      return;
    }
    if (!this.phoneNumber.trim()) {
      this.error.set('Please enter a phone number.');
      return;
    }
    if (this.gender === Gender.Unspecified) {
      this.error.set('Please select a gender.');
      return;
    }

    this.saving.set(true);
    this.error.set('');
    this.auth
      .completeFirstLogin({
        currentPassword: this.currentPassword,
        newPassword: this.newPassword,
        confirmNewPassword: this.confirmNewPassword,
        phoneNumber: this.phoneNumber.trim(),
        gender: this.gender,
        dateOfBirth: this.dateOfBirth || null,
        parentName: this.parentName.trim() || null,
        address: this.address.trim() || null,
      })
      .subscribe({
        next: () => {
          this.saving.set(false);
          void this.router.navigateByUrl('/student');
        },
        error: (err) => {
          this.saving.set(false);
          this.error.set(
            err?.error?.detail ||
              (err?.error?.errors
                ? Object.values(err.error.errors).flat().join(' ')
                : 'Could not complete setup. Please check your details.'),
          );
        },
      });
  }

  signOut(): void {
    this.auth.logout();
    void this.router.navigateByUrl('/student/login');
  }
}
