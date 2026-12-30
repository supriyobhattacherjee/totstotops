import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import {
  BoardDto,
  ClassLevelDto,
  Gender,
  StudentDto,
} from '../../core/models/application-dtos';
import { AdminApiService } from '../../core/services/admin-api.service';

interface CredentialsModalState {
  fullName: string;
  email: string;
  username: string;
  temporaryPassword: string;
  emailSent: boolean;
  emailStatus: string;
  isReset: boolean;
}

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DatePipe, FormsModule],
  selector: 'app-students-manager',
  template: `
    <div class="page-head">
      <div>
        <div class="eyebrow">USER MANAGEMENT</div>
        <h1>Students</h1>
        <p>Create student accounts with basic details, share login credentials immediately or via email, and track first-login onboarding.</p>
      </div>
      <button type="button" class="btn-primary" (click)="openCreateModal()">+ Add student</button>
    </div>

    <div class="toolbar">
      <input
        type="search"
        class="search-input"
        [ngModel]="search()"
        (ngModelChange)="search.set($event)"
        (keyup.enter)="loadStudents()"
        placeholder="Search by name, username, or email…"
        aria-label="Search students"
      />
      <button type="button" class="btn-secondary" (click)="loadStudents()">Search</button>
      @if (search()) {
        <button type="button" class="btn-link" (click)="search.set(''); loadStudents()">Clear</button>
      }
      <div class="summary-stats">
        <span><strong>{{ students().length }}</strong> total</span>
        <span><strong>{{ pendingCount() }}</strong> pending first login</span>
      </div>
    </div>

    @if (feedback()) {
      <div class="banner success" role="status">{{ feedback() }}</div>
    }

    @if (loading()) {
      <div class="empty-card">Loading students…</div>
    } @else if (students().length === 0) {
      <div class="empty-card">
        <strong>No students found</strong>
        <p>Click “Add student” to create a student account and generate their login credentials.</p>
      </div>
    } @else {
      <div class="table-wrap">
        <table class="data-table">
          <thead>
            <tr>
              <th>Student</th>
              <th>Username</th>
              <th>Board / Class</th>
              <th>Demographics</th>
              <th>Onboarding</th>
              <th>Credentials</th>
              <th>Last Login</th>
              <th class="actions-col">Actions</th>
            </tr>
          </thead>
          <tbody>
            @for (s of students(); track s.id) {
              <tr [class.inactive]="!s.isActive">
                <td>
                  <div class="student-cell">
                    <strong>{{ s.fullName }}</strong>
                    <small>{{ s.email }}</small>
                  </div>
                </td>
                <td><code>{{ s.username }}</code></td>
                <td>
                  @if (s.boardName || s.className) {
                    <span>{{ s.boardName || '—' }} · {{ s.className || '—' }}</span>
                  } @else {
                    <span class="muted">Not assigned</span>
                  }
                </td>
                <td>
                  @if (s.phoneNumber || s.gender !== 0) {
                    <div class="demo-cell">
                      <span>{{ s.phoneNumber || '—' }}</span>
                      <small>{{ genderLabel(s.gender) }}</small>
                    </div>
                  } @else {
                    <span class="muted">Pending update</span>
                  }
                </td>
                <td>
                  @if (!s.isActive) {
                    <span class="pill inactive">Inactive</span>
                  } @else if (s.mustChangePassword || !s.onboardingCompleted) {
                    <span class="pill pending">First login pending</span>
                  } @else {
                    <span class="pill active">Completed</span>
                  }
                </td>
                <td>
                  <div class="cred-cell">
                    <span class="cred-status">{{ s.credentialsDeliveryStatus || 'Created' }}</span>
                    @if (s.credentialsSentAt) {
                      <small>{{ s.credentialsSentAt | date: 'short' }}</small>
                    }
                  </div>
                </td>
                <td>
                  @if (s.lastLoginAt) {
                    <span>{{ s.lastLoginAt | date: 'short' }}</span>
                  } @else {
                    <span class="muted">Never</span>
                  }
                </td>
                <td class="actions-col">
                  <button type="button" class="btn-chip" (click)="openEditModal(s)">Edit</button>
                  <button type="button" class="btn-chip warn" (click)="resetPassword(s)">Reset pwd</button>
                  <button type="button" class="btn-chip danger" (click)="deleteStudent(s)">Delete</button>
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    }

    @if (showFormModal()) {
      <div class="modal-backdrop" (click)="closeFormModal()">
        <div class="modal" role="dialog" aria-modal="true" (click)="$event.stopPropagation()">
          <header class="modal-head">
            <div>
              <h2>{{ editingStudent() ? 'Edit student' : 'Create student account' }}</h2>
              <p>
                {{
                  editingStudent()
                    ? 'Update basic student details or account status.'
                    : 'Enter basic details. A username and temporary password can be auto-generated and shared right away.'
                }}
              </p>
            </div>
            <button type="button" class="close-btn" (click)="closeFormModal()" aria-label="Close">×</button>
          </header>

          @if (formError()) {
            <div class="banner error">{{ formError() }}</div>
          }

          <form class="form-grid" (ngSubmit)="saveStudent()">
            <label class="full">
              Full Name *
              <input type="text" [(ngModel)]="form.fullName" name="fullName" required placeholder="e.g. Aarav Sharma" />
            </label>
            <label class="full">
              Email Address *
              <input type="email" [(ngModel)]="form.email" name="email" required placeholder="e.g. aarav.parent@example.com" />
            </label>

            @if (!editingStudent()) {
              <label>
                Username <span class="hint">(auto-generated if blank)</span>
                <input type="text" [(ngModel)]="form.username" name="username" placeholder="aarav.sharma" />
              </label>
              <label>
                Temporary Password <span class="hint">(auto-generated if blank)</span>
                <input type="text" [(ngModel)]="form.password" name="password" placeholder="Min 8 characters" />
              </label>
            }

            <label>
              Board <span class="hint">(optional)</span>
              <select [(ngModel)]="form.boardId" name="boardId">
                <option value="">Not assigned</option>
                @for (b of boards(); track b.id) {
                  <option [value]="b.id">{{ b.name }}</option>
                }
              </select>
            </label>
            <label>
              Class <span class="hint">(optional)</span>
              <select [(ngModel)]="form.classLevelId" name="classLevelId">
                <option value="">Not assigned</option>
                @for (c of classes(); track c.id) {
                  <option [value]="c.id">{{ c.name }}</option>
                }
              </select>
            </label>

            @if (!editingStudent()) {
              <label class="checkbox-row full">
                <input type="checkbox" [(ngModel)]="form.sendEmail" name="sendEmail" />
                <span>Send login username and temporary password to email automatically</span>
              </label>
            } @else {
              <label class="checkbox-row full">
                <input type="checkbox" [(ngModel)]="form.isActive" name="isActive" />
                <span>Account is active (student can sign in)</span>
              </label>
            }

            <div class="modal-actions full">
              <button type="button" class="btn-secondary" (click)="closeFormModal()">Cancel</button>
              <button type="submit" class="btn-primary" [disabled]="saving()">
                {{ saving() ? 'Saving…' : editingStudent() ? 'Save changes' : 'Create student & get login' }}
              </button>
            </div>
          </form>
        </div>
      </div>
    }

    @if (credentialsModal(); as cred) {
      <div class="modal-backdrop" (click)="credentialsModal.set(null)">
        <div class="modal cred-modal" role="dialog" aria-modal="true" (click)="$event.stopPropagation()">
          <header class="modal-head">
            <div>
              <div class="eyebrow success-text">
                {{ cred.isReset ? 'PASSWORD RESET' : 'STUDENT CREATED' }}
              </div>
              <h2>Share login credentials now</h2>
              <p>
                For security, the temporary password is only shown here once. After first login,
                <strong>{{ cred.fullName }}</strong> will be required to change their password and update phone number &amp; gender.
              </p>
            </div>
            <button type="button" class="close-btn" (click)="credentialsModal.set(null)" aria-label="Close">×</button>
          </header>

          <div class="email-pill" [class.sent]="cred.emailSent">
            {{ cred.emailSent ? '✉ Email sent:' : 'ℹ Share manually:' }} {{ cred.emailStatus }}
          </div>

          <div class="cred-box">
            <div class="cred-row">
              <span>Login URL</span>
              <code>{{ loginUrl }}</code>
              <button type="button" class="copy-btn" (click)="copyText(loginUrl, 'url')">
                {{ copiedKey() === 'url' ? 'Copied!' : 'Copy' }}
              </button>
            </div>
            <div class="cred-row">
              <span>Username</span>
              <code>{{ cred.username }}</code>
              <button type="button" class="copy-btn" (click)="copyText(cred.username, 'username')">
                {{ copiedKey() === 'username' ? 'Copied!' : 'Copy' }}
              </button>
            </div>
            <div class="cred-row">
              <span>Temporary Password</span>
              <code class="pwd">{{ showTempPassword() ? cred.temporaryPassword : '••••••••••' }}</code>
              <div class="inline-btns">
                <button type="button" class="copy-btn" (click)="showTempPassword.set(!showTempPassword())">
                  {{ showTempPassword() ? 'Hide' : 'Show' }}
                </button>
                <button type="button" class="copy-btn" (click)="copyText(cred.temporaryPassword, 'password')">
                  {{ copiedKey() === 'password' ? 'Copied!' : 'Copy' }}
                </button>
              </div>
            </div>
          </div>

          <div class="modal-actions full">
            <button type="button" class="btn-secondary" (click)="copyShareMessage(cred)">
              {{ copiedKey() === 'message' ? '✓ Full message copied!' : 'Copy full message for email / WhatsApp' }}
            </button>
            <button type="button" class="btn-primary" (click)="credentialsModal.set(null)">Done</button>
          </div>
        </div>
      </div>
    }
  `,
  styles: `
    :host { display: block; }
    .page-head { display: flex; justify-content: space-between; align-items: flex-start; gap: 16px; margin-bottom: 24px; }
    .eyebrow { font-size: 10px; font-weight: 800; letter-spacing: 1.4px; color: #256b83; margin-bottom: 6px; }
    .success-text { color: #1f7a5a; }
    h1 { margin: 0; font-size: 28px; color: #102b46; }
    .page-head p { margin: 6px 0 0; color: #5b6f84; font-size: 14px; max-width: 680px; }
    .toolbar { display: flex; align-items: center; gap: 10px; margin-bottom: 18px; flex-wrap: wrap; }
    .search-input { flex: 1; min-width: 240px; max-width: 400px; padding: 9px 12px; border: 1px solid #d4dde8; border-radius: 8px; background: #fff; }
    .summary-stats { margin-left: auto; display: flex; gap: 16px; font-size: 13px; color: #5b6f84; }
    .summary-stats strong { color: #102b46; }
    .btn-primary { background: #102b46; color: #fff; border: none; border-radius: 8px; padding: 10px 18px; font-weight: 600; font-size: 13px; }
    .btn-primary:hover { background: #1a4168; }
    .btn-primary:disabled { opacity: 0.6; cursor: not-allowed; }
    .btn-secondary { background: #fff; color: #172b4d; border: 1px solid #cdd7e3; border-radius: 8px; padding: 9px 16px; font-weight: 600; font-size: 13px; }
    .btn-link { background: transparent; border: none; color: #256b83; font-weight: 600; font-size: 13px; padding: 6px; }
    .banner { padding: 11px 14px; border-radius: 8px; font-size: 13px; margin-bottom: 16px; }
    .banner.success { background: #e6f6ef; color: #196348; border: 1px solid #b8e3d0; }
    .banner.error { background: #fdecec; color: #a32626; border: 1px solid #f4c4c4; }
    .empty-card { background: #fff; border: 1px dashed #cdd7e3; border-radius: 12px; padding: 48px 24px; text-align: center; color: #5b6f84; }
    .empty-card strong { display: block; color: #102b46; font-size: 16px; margin-bottom: 6px; }
    .table-wrap { background: #fff; border: 1px solid #e4eaf2; border-radius: 12px; overflow-x: auto; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 13px; min-width: 900px; }
    .data-table th { text-align: left; padding: 12px 14px; font-size: 11px; text-transform: uppercase; letter-spacing: .6px; color: #6a7d90; border-bottom: 1px solid #e8edf3; background: #f8fafc; }
    .data-table td { padding: 12px 14px; border-bottom: 1px solid #f0f4f8; vertical-align: middle; }
    .data-table tr:last-child td { border-bottom: none; }
    .data-table tr.inactive { opacity: 0.65; }
    .student-cell, .demo-cell, .cred-cell { display: grid; gap: 2px; }
    .student-cell small, .demo-cell small, .cred-cell small { color: #6a7d90; font-size: 11px; }
    .cred-status { font-size: 12px; color: #364b63; max-width: 190px; }
    code { background: #f1f5f9; padding: 2px 6px; border-radius: 5px; font-size: 12px; color: #102b46; }
    .muted { color: #8b9bb0; font-size: 12px; }
    .pill { display: inline-block; padding: 3px 9px; border-radius: 999px; font-size: 11px; font-weight: 700; white-space: nowrap; }
    .pill.active { background: #e6f6ef; color: #196348; }
    .pill.pending { background: #fff4df; color: #8f5b00; }
    .pill.inactive { background: #f1f3f5; color: #616e7c; }
    .actions-col { text-align: right; white-space: nowrap; }
    .btn-chip { border: 1px solid #d4dde8; background: #fff; color: #172b4d; padding: 5px 10px; border-radius: 6px; font-size: 12px; font-weight: 600; margin-left: 4px; }
    .btn-chip.warn { color: #8f5b00; border-color: #f0d7a3; background: #fffaf0; }
    .btn-chip.danger { color: #a32626; border-color: #f2c6c6; background: #fff5f5; }
    .modal-backdrop { position: fixed; inset: 0; background: rgba(16, 43, 70, 0.48); display: grid; place-items: center; padding: 20px; z-index: 50; }
    .modal { background: #fff; border-radius: 14px; width: 100%; max-width: 580px; padding: 24px; box-shadow: 0 24px 60px rgba(16, 43, 70, 0.25); max-height: 92vh; overflow-y: auto; }
    .modal-head { display: flex; justify-content: space-between; align-items: flex-start; gap: 12px; margin-bottom: 18px; }
    .modal-head h2 { margin: 0; font-size: 20px; color: #102b46; }
    .modal-head p { margin: 5px 0 0; font-size: 13px; color: #5b6f84; }
    .close-btn { border: none; background: #f1f5f9; width: 32px; height: 32px; border-radius: 8px; font-size: 20px; color: #475569; line-height: 1; }
    .form-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 14px; }
    .form-grid label { display: grid; gap: 5px; font-size: 12px; font-weight: 600; color: #364b63; }
    .form-grid input, .form-grid select { padding: 9px 11px; border: 1px solid #d4dde8; border-radius: 8px; font-size: 13px; font-weight: 400; color: #102b46; }
    .form-grid .full { grid-column: 1 / -1; }
    .hint { font-weight: 400; color: #7c8fa6; }
    .checkbox-row { display: flex !important; align-items: center; gap: 9px; font-weight: 500 !important; background: #f8fafc; padding: 10px 12px; border-radius: 8px; border: 1px solid #e8edf3; }
    .checkbox-row input { width: 16px; height: 16px; margin: 0; }
    .modal-actions { display: flex; justify-content: flex-end; gap: 10px; margin-top: 8px; flex-wrap: wrap; }
    .email-pill { padding: 10px 12px; border-radius: 8px; background: #fff8e6; border: 1px solid #f0d7a3; color: #805200; font-size: 13px; margin-bottom: 16px; }
    .email-pill.sent { background: #e6f6ef; border-color: #b8e3d0; color: #196348; }
    .cred-box { background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 10px; padding: 12px 14px; display: grid; gap: 10px; margin-bottom: 16px; }
    .cred-row { display: grid; grid-template-columns: 140px 1fr auto; gap: 10px; align-items: center; font-size: 13px; }
    .cred-row span { color: #5b6f84; font-weight: 600; }
    .cred-row code { font-size: 13px; padding: 5px 8px; word-break: break-all; }
    .cred-row code.pwd { font-weight: 700; letter-spacing: 0.4px; }
    .inline-btns { display: flex; gap: 6px; }
    .copy-btn { border: 1px solid #cdd7e3; background: #fff; color: #102b46; border-radius: 6px; padding: 5px 10px; font-size: 12px; font-weight: 600; }
    @media (max-width: 640px) {
      .form-grid { grid-template-columns: 1fr; }
      .cred-row { grid-template-columns: 1fr; gap: 4px; }
      .page-head { flex-direction: column; }
    }
  `,
})
export class StudentsManagerComponent {
  private readonly api = inject(AdminApiService);

  readonly students = signal<StudentDto[]>([]);
  readonly boards = signal<BoardDto[]>([]);
  readonly classes = signal<ClassLevelDto[]>([]);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly search = signal('');
  readonly feedback = signal('');
  readonly formError = signal('');

  readonly showFormModal = signal(false);
  readonly editingStudent = signal<StudentDto | null>(null);
  readonly credentialsModal = signal<CredentialsModalState | null>(null);
  readonly showTempPassword = signal(true);
  readonly copiedKey = signal('');

  readonly pendingCount = computed(
    () => this.students().filter((s) => s.isActive && (s.mustChangePassword || !s.onboardingCompleted)).length,
  );

  readonly loginUrl = typeof window !== 'undefined' ? `${window.location.origin}/student/login` : '/student/login';

  form = this.blankForm();

  constructor() {
    forkJoin({
      students: this.api.getStudents(),
      boards: this.api.getBoards(),
      classes: this.api.getClasses(),
    }).subscribe({
      next: ({ students, boards, classes }) => {
        this.students.set(students);
        this.boards.set(boards);
        this.classes.set(classes);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  loadStudents(): void {
    this.loading.set(true);
    this.api.getStudents(this.search()).subscribe({
      next: (list) => {
        this.students.set(list);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  openCreateModal(): void {
    this.editingStudent.set(null);
    this.form = this.blankForm();
    this.formError.set('');
    this.showFormModal.set(true);
  }

  openEditModal(student: StudentDto): void {
    this.editingStudent.set(student);
    this.form = {
      fullName: student.fullName,
      email: student.email,
      username: student.username,
      password: '',
      boardId: student.boardId ?? '',
      classLevelId: student.classLevelId ?? '',
      sendEmail: false,
      isActive: student.isActive,
    };
    this.formError.set('');
    this.showFormModal.set(true);
  }

  closeFormModal(): void {
    this.showFormModal.set(false);
    this.editingStudent.set(null);
    this.formError.set('');
  }

  saveStudent(): void {
    if (!this.form.fullName.trim() || !this.form.email.trim()) {
      this.formError.set('Full name and email address are required.');
      return;
    }

    this.saving.set(true);
    this.formError.set('');
    const editing = this.editingStudent();

    if (editing) {
      this.api
        .updateStudent(editing.id, {
          fullName: this.form.fullName.trim(),
          email: this.form.email.trim(),
          boardId: this.form.boardId || null,
          classLevelId: this.form.classLevelId || null,
          isActive: this.form.isActive,
        })
        .subscribe({
          next: (updated) => {
            this.students.update((list) => list.map((s) => (s.id === updated.id ? updated : s)));
            this.saving.set(false);
            this.closeFormModal();
            this.showFeedback(`Updated ${updated.fullName}.`);
          },
          error: (err) => {
            this.saving.set(false);
            this.formError.set(err?.error?.detail || 'Could not update student.');
          },
        });
      return;
    }

    this.api
      .createStudent({
        fullName: this.form.fullName.trim(),
        email: this.form.email.trim(),
        username: this.form.username.trim() || null,
        password: this.form.password.trim() || null,
        boardId: this.form.boardId || null,
        classLevelId: this.form.classLevelId || null,
        sendEmail: this.form.sendEmail,
      })
      .subscribe({
        next: (result) => {
          this.students.update((list) => [result.student, ...list]);
          this.saving.set(false);
          this.closeFormModal();
          this.showTempPassword.set(true);
          this.copiedKey.set('');
          this.credentialsModal.set({
            fullName: result.student.fullName,
            email: result.student.email,
            username: result.username,
            temporaryPassword: result.temporaryPassword,
            emailSent: result.emailSent,
            emailStatus: result.emailStatus,
            isReset: false,
          });
        },
        error: (err) => {
          this.saving.set(false);
          this.formError.set(err?.error?.detail || 'Could not create student.');
        },
      });
  }

  resetPassword(student: StudentDto): void {
    const confirmed = window.confirm(
      `Reset password for ${student.fullName} (${student.username})? They will have to change it on their next login.`,
    );
    if (!confirmed) return;

    this.api.resetStudentPassword(student.id, { sendEmail: true }).subscribe({
      next: (result) => {
        this.loadStudents();
        this.showTempPassword.set(true);
        this.copiedKey.set('');
        this.credentialsModal.set({
          fullName: student.fullName,
          email: student.email,
          username: result.username,
          temporaryPassword: result.temporaryPassword,
          emailSent: result.emailSent,
          emailStatus: result.emailStatus,
          isReset: true,
        });
      },
    });
  }

  deleteStudent(student: StudentDto): void {
    const confirmed = window.confirm(`Delete student account for ${student.fullName}?`);
    if (!confirmed) return;

    this.api.deleteStudent(student.id).subscribe({
      next: () => {
        this.students.update((list) => list.filter((s) => s.id !== student.id));
        this.showFeedback(`Deleted ${student.fullName}.`);
      },
    });
  }

  copyShareMessage(cred: CredentialsModalState): void {
    const message = [
      `Hello ${cred.fullName},`,
      '',
      cred.isReset
        ? 'Your TotsToTops password has been reset.'
        : 'Welcome to TotsToTops! Your student login is ready.',
      `Login URL: ${this.loginUrl}`,
      `Username: ${cred.username}`,
      `Temporary Password: ${cred.temporaryPassword}`,
      '',
      'On your first login, you will be asked to change your password and update your phone number and gender.',
    ].join('\n');
    this.copyText(message, 'message');
  }

  copyText(text: string, key: string): void {
    if (navigator.clipboard) {
      void navigator.clipboard.writeText(text);
    }
    this.copiedKey.set(key);
    setTimeout(() => {
      if (this.copiedKey() === key) this.copiedKey.set('');
    }, 2200);
  }

  genderLabel(gender: Gender): string {
    switch (gender) {
      case Gender.Male:
        return 'Male';
      case Gender.Female:
        return 'Female';
      case Gender.Other:
        return 'Other';
      case Gender.PreferNotToSay:
        return 'Prefer not to say';
      default:
        return 'Unspecified';
    }
  }

  private showFeedback(msg: string): void {
    this.feedback.set(msg);
    setTimeout(() => {
      if (this.feedback() === msg) this.feedback.set('');
    }, 3500);
  }

  private blankForm() {
    return {
      fullName: '',
      email: '',
      username: '',
      password: '',
      boardId: '',
      classLevelId: '',
      sendEmail: true,
      isActive: true,
    };
  }
}
