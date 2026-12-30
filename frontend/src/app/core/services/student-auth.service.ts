import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { tap } from 'rxjs';
import {
  CompleteFirstLoginRequest,
  StudentDto,
  StudentLoginRequest,
  StudentLoginResponse,
  UpdateStudentProfileRequest,
} from '../models/application-dtos';
import { StudentProfileService } from './student-profile.service';

const TOKEN_KEY = 'totstotops.studentAuthToken';
const USER_KEY = 'totstotops.studentAuthUser';
const EXPIRES_KEY = 'totstotops.studentAuthExpiresAt';

@Injectable({ providedIn: 'root' })
export class StudentAuthService {
  private readonly http = inject(HttpClient);
  private readonly profile = inject(StudentProfileService);

  readonly token = signal<string | null>(this.readToken());
  readonly student = signal<StudentDto | null>(this.readStudent());

  readonly isAuthenticated = computed(() => {
    const t = this.token();
    const s = this.student();
    if (!t || !s) return false;
    const expiresAt = this.readExpiresAt();
    if (expiresAt && Date.now() >= Date.parse(expiresAt)) return false;
    return true;
  });

  readonly mustCompleteOnboarding = computed(() => {
    const s = this.student();
    return !!s && (s.mustChangePassword || !s.onboardingCompleted);
  });

  constructor() {
    const existing = this.student();
    if (existing && this.isAuthenticated()) {
      this.syncProfile(existing);
    }
  }

  login(request: StudentLoginRequest) {
    return this.http.post<StudentLoginResponse>('/api/auth/student/login', request).pipe(
      tap((res) => this.persistSession(res)),
    );
  }

  refreshMe() {
    return this.http.get<StudentDto>('/api/auth/student/me').pipe(
      tap((student) => {
        this.student.set(student);
        this.storeStudent(student);
        this.syncProfile(student);
      }),
    );
  }

  completeFirstLogin(request: CompleteFirstLoginRequest) {
    return this.http
      .post<StudentLoginResponse>('/api/auth/student/complete-onboarding', request)
      .pipe(tap((res) => this.persistSession(res)));
  }

  updateProfile(request: UpdateStudentProfileRequest) {
    return this.http.put<StudentDto>('/api/auth/student/profile', request).pipe(
      tap((student) => {
        this.student.set(student);
        this.storeStudent(student);
        this.syncProfile(student);
      }),
    );
  }

  logout(): void {
    this.token.set(null);
    this.student.set(null);
    try {
      localStorage.removeItem(TOKEN_KEY);
      localStorage.removeItem(USER_KEY);
      localStorage.removeItem(EXPIRES_KEY);
    } catch {
      // Ignore storage errors.
    }
  }

  private persistSession(res: StudentLoginResponse): void {
    this.token.set(res.accessToken);
    this.student.set(res.student);
    try {
      localStorage.setItem(TOKEN_KEY, res.accessToken);
      localStorage.setItem(EXPIRES_KEY, res.expiresAt);
    } catch {
      // Ignore storage errors.
    }
    this.storeStudent(res.student);
    this.syncProfile(res.student);
  }

  private storeStudent(student: StudentDto): void {
    try {
      localStorage.setItem(USER_KEY, JSON.stringify(student));
    } catch {
      // Ignore storage errors.
    }
  }

  private syncProfile(student: StudentDto): void {
    this.profile.studentId.set(student.id);
    this.profile.setDisplayName(student.fullName);
    try {
      localStorage.setItem('totstotops.studentId', student.id);
    } catch {
      // Ignore storage errors.
    }
  }

  private readToken(): string | null {
    try {
      return localStorage.getItem(TOKEN_KEY);
    } catch {
      return null;
    }
  }

  private readExpiresAt(): string | null {
    try {
      return localStorage.getItem(EXPIRES_KEY);
    } catch {
      return null;
    }
  }

  private readStudent(): StudentDto | null {
    try {
      const raw = localStorage.getItem(USER_KEY);
      return raw ? (JSON.parse(raw) as StudentDto) : null;
    } catch {
      return null;
    }
  }
}
