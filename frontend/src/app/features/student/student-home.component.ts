import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import {
  BoardDto,
  ClassLevelDto,
  StudentAttemptSummaryDto,
  StudentCatalogItemDto,
  SubjectDto,
} from '../../core/models/application-dtos';
import { StudentApiService } from '../../core/services/student-api.service';
import { StudentAuthService } from '../../core/services/student-auth.service';
import { StudentProfileService } from '../../core/services/student-profile.service';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DatePipe, FormsModule, RouterLink],
  selector: 'app-student-home',
  template: `
    <main class="student-page">
      <header class="topbar">
        <a class="brand" routerLink="/student">
          <span class="logo">T</span>
          <strong>TotsToTops</strong>
        </a>
        <nav class="top-nav" aria-label="Portal links">
          <a routerLink="/student" class="nav-active">Practice</a>
          <a routerLink="/parent-dashboard">Parent View</a>
          <a routerLink="/admin">Admin</a>
        </nav>
        <div class="profile-chip">
          <span class="student-badge" [title]="auth.student()?.username || ''">
            {{ profile.displayName() || 'Student' }}
          </span>
          <button type="button" class="copy-id" (click)="copyStudentId()" [title]="'Student ID: ' + profile.studentId()">
            {{ copied() ? 'ID Copied!' : 'Copy ID' }}
          </button>
          <button type="button" class="copy-id" (click)="signOut()">Sign out</button>
        </div>
      </header>

      <section class="welcome">
        <div class="eyebrow">YOUR LEARNING SPACE</div>
        <h1>
          @if (profile.displayName()) {
            Hi {{ profile.displayName() }}, ready to practice?
          } @else {
            What would you like to practice?
          }
        </h1>
        <p>Choose a question set to start your test. Papers with written or drawing questions let you upload photos or PDFs of your answers.</p>
      </section>

      <div class="view-tabs" role="tablist">
        <button type="button" role="tab" [attr.aria-selected]="tab() === 'catalog'" [class.active]="tab() === 'catalog'" (click)="tab.set('catalog')">
          Practice Sets ({{ filteredCatalog().length }})
        </button>
        <button type="button" role="tab" [attr.aria-selected]="tab() === 'history'" [class.active]="tab() === 'history'" (click)="openHistory()">
          My Past Tests ({{ attempts().length }})
        </button>
      </div>

      @if (tab() === 'catalog') {
        <section class="filters" aria-label="Filter question sets">
          <select [ngModel]="boardFilter()" (ngModelChange)="onBoardChange($event)" aria-label="Filter by board">
            <option value="">All Boards</option>
            @for (board of boards(); track board.id) {
              <option [value]="board.id">{{ board.name }}</option>
            }
          </select>
          <select [ngModel]="classFilter()" (ngModelChange)="onClassChange($event)" aria-label="Filter by class">
            <option value="">All Classes</option>
            @for (level of classes(); track level.id) {
              <option [value]="level.id">{{ level.name }}</option>
            }
          </select>
          <select [ngModel]="subjectFilter()" (ngModelChange)="subjectFilter.set($event)" aria-label="Filter by subject">
            <option value="">All Subjects</option>
            @for (subject of visibleSubjects(); track subject.id) {
              <option [value]="subject.id">{{ subject.name }}</option>
            }
          </select>
          @if (boardFilter() || classFilter() || subjectFilter()) {
            <button type="button" class="clear-btn" (click)="clearFilters()">Clear filters</button>
          }
        </section>

        @if (loading()) {
          <div class="empty">Loading your assigned exams…</div>
        } @else if (filteredCatalog().length === 0) {
          <div class="empty">No practice sets have been assigned to you yet. Ask your administrator to assign an exam.</div>
        } @else {
          <section class="catalog">
            @for (item of filteredCatalog(); track item.id) {
              <button type="button" class="set-card" (click)="startSet(item)">
                <span class="card-icon" [class.booster]="item.type === 1" [class.written]="item.theoreticalQuestionCount > 0">
                  {{ item.type === 1 ? '✦' : item.theoreticalQuestionCount > 0 ? '📄' : '✎' }}
                </span>
                <span class="set-copy">
                  <strong>{{ item.title }}</strong>
                  <small>{{ item.boardName }} · {{ item.className }} · {{ item.subjectName }}</small>
                  @if (item.description) {
                    <span class="desc">{{ item.description }}</span>
                  }
                  <span class="badges">
                    <span class="badge">{{ item.questionCount }} questions</span>
                    <span class="badge diff">{{ difficultyLabel(item.difficulty) }}</span>
                    @if (item.timeLimitMinutes) {
                      <span class="badge">{{ item.timeLimitMinutes }} min</span>
                    }
                    @if (item.theoreticalQuestionCount > 0) {
                      <span class="badge written">{{ item.theoreticalQuestionCount }} written</span>
                    }
                    @if (item.allowsFileUpload) {
                      <span class="badge upload">File upload</span>
                    }
                  </span>
                </span>
                <span class="go">Start →</span>
              </button>
            }
          </section>
        }
      } @else {
        @if (historyLoading()) {
          <div class="empty">Loading your past tests…</div>
        } @else if (attempts().length === 0) {
          <div class="empty">You haven't submitted a test yet. Pick a practice set to begin!</div>
        } @else {
          <section class="history-list">
            @for (attempt of attempts(); track attempt.attemptId) {
              <a class="history-card" [routerLink]="['/student/attempts', attempt.attemptId]">
                <div class="history-main">
                  <strong>{{ attempt.questionSetTitle }}</strong>
                  <small>{{ attempt.boardName }} · {{ attempt.className }} · {{ attempt.subjectName }} · {{ attempt.completedAt | date:'medium' }}</small>
                </div>
                <div class="history-meta">
                  @if (attempt.attachmentCount > 0) {
                    <span class="badge upload">{{ attempt.attachmentCount }} file{{ attempt.attachmentCount === 1 ? '' : 's' }}</span>
                  }
                  @if (attempt.requiresManualReview) {
                    <span class="badge pending">Pending Review</span>
                  } @else if (attempt.isPassed) {
                    <span class="badge pass">Passed</span>
                  } @else {
                    <span class="badge retry">Needs Practice</span>
                  }
                  <strong class="score">{{ attempt.requiresManualReview && attempt.isPassed === null ? '—' : attempt.scorePercent + '%' }}</strong>
                </div>
              </a>
            }
          </section>
        }
      }
    </main>
  `,
  styles: `
    :host { display: block; min-height: 100vh; background: #f4f8f6; }
    .student-page { max-width: 1020px; margin: auto; padding: 24px 24px 72px; }
    .topbar { display: flex; align-items: center; gap: 16px; flex-wrap: wrap; color: #23455b; font-size: 13px; }
    .brand { display: flex; align-items: center; gap: 10px; }
    .logo { width: 32px; height: 32px; display: grid; place-items: center; background: #79ceb0; border-radius: 10px; color: #16455a; font-weight: 900; }
    .top-nav { display: flex; gap: 14px; margin-left: 12px; font-size: 12px; color: #67808f; }
    .top-nav a:hover, .top-nav a.nav-active { color: #1e4057; font-weight: 700; }
    .profile-chip { margin-left: auto; display: flex; align-items: center; gap: 6px; background: #fff; border: 1px solid #d9e8e2; border-radius: 999px; padding: 4px 6px 4px 12px; }
    .name-input { border: 0; outline: 0; width: 120px; font-size: 12px; color: #23455b; background: transparent; }
    .copy-id { border: 0; border-radius: 999px; background: #e6f5ee; color: #2d755c; font-size: 10px; font-weight: 700; padding: 5px 10px; }
    .welcome { padding: 44px 0 22px; }
    .eyebrow { color: #4d8f79; font-size: 10px; font-weight: 800; letter-spacing: 1.4px; }
    .welcome h1 { color: #1e4057; font-size: 28px; letter-spacing: -.6px; margin: 8px 0; }
    .welcome p { color: #647d88; font-size: 13px; margin: 0; max-width: 680px; line-height: 1.6; }
    .view-tabs { display: flex; gap: 8px; border-bottom: 1px solid #dce8e3; margin-bottom: 16px; }
    .view-tabs button { border: 0; border-bottom: 2px solid transparent; background: transparent; padding: 10px 14px; color: #6f8690; font-size: 12px; font-weight: 700; }
    .view-tabs button.active { color: #1f5c4a; border-color: #46a584; }
    .filters { display: flex; flex-wrap: wrap; gap: 10px; margin-bottom: 16px; }
    .filters select { border: 1px solid #d9e6e1; border-radius: 9px; background: #fff; color: #2c4a60; padding: 8px 12px; font-size: 12px; }
    .clear-btn { border: 0; background: transparent; color: #3a7c66; font-size: 12px; font-weight: 700; padding: 6px 8px; }
    .catalog { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 14px; }
    .set-card { display: flex; align-items: flex-start; gap: 14px; text-align: left; background: #fff; border: 1px solid #e1ede8; border-radius: 14px; padding: 18px; box-shadow: 0 6px 16px #294b3708; transition: border-color .15s, transform .15s; }
    .set-card:hover { border-color: #79ceb0; transform: translateY(-1px); }
    .card-icon { width: 42px; height: 42px; flex-shrink: 0; display: grid; place-items: center; border-radius: 12px; background: #e6f5ee; color: #388267; font-size: 18px; }
    .card-icon.booster { background: #f1edfc; color: #7560b0; }
    .card-icon.written { background: #fff3df; color: #b5741d; }
    .set-copy { flex: 1; min-width: 0; }
    .set-copy strong, .set-copy small, .desc { display: block; }
    .set-copy strong { color: #224259; font-size: 14px; line-height: 1.35; }
    .set-copy small { margin-top: 4px; color: #718794; font-size: 11px; }
    .desc { margin-top: 7px; color: #7c919b; font-size: 11px; line-height: 1.45; display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden; }
    .badges { display: flex; flex-wrap: wrap; gap: 6px; margin-top: 10px; }
    .badge { padding: 4px 8px; border-radius: 999px; background: #eff4f2; color: #4f6b60; font-size: 10px; font-weight: 700; }
    .badge.diff { background: #eef4fa; color: #3f6686; }
    .badge.written { background: #fff3df; color: #9c6211; }
    .badge.upload { background: #e7f3ff; color: #24639c; }
    .badge.pending { background: #fff4df; color: #9e6514; }
    .badge.pass { background: #e6f6ee; color: #287556; }
    .badge.retry { background: #fff0ee; color: #a1443a; }
    .go { color: #2d7d63; font-size: 12px; font-weight: 800; white-space: nowrap; align-self: center; }
    .history-list { display: grid; gap: 10px; }
    .history-card { display: flex; align-items: center; justify-content: space-between; gap: 14px; background: #fff; border: 1px solid #e1ede8; border-radius: 12px; padding: 16px 18px; }
    .history-card:hover { border-color: #79ceb0; }
    .history-main strong { display: block; color: #224259; font-size: 14px; }
    .history-main small { display: block; margin-top: 4px; color: #748a96; font-size: 11px; }
    .history-meta { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; }
    .student-badge { font-size: 13px; font-weight: 700; color: #1e4057; padding: 0 6px; }
    .score { min-width: 48px; text-align: right; color: #1e4057; font-size: 16px; }
    .empty { padding: 32px; background: #fff; border: 1px solid #e1ede8; border-radius: 12px; color: #6f8690; font-size: 13px; text-align: center; }
    @media (max-width: 720px) { .catalog { grid-template-columns: 1fr; } .profile-chip { margin-left: 0; width: 100%; justify-content: space-between; } .history-card { flex-direction: column; align-items: flex-start; } }
  `,
})
export class StudentHomeComponent {
  private readonly api = inject(StudentApiService);
  private readonly router = inject(Router);
  readonly auth = inject(StudentAuthService);
  readonly profile = inject(StudentProfileService);

  readonly boards = signal<BoardDto[]>([]);
  readonly classes = signal<ClassLevelDto[]>([]);
  readonly subjects = signal<SubjectDto[]>([]);
  readonly catalog = signal<StudentCatalogItemDto[]>([]);
  readonly attempts = signal<StudentAttemptSummaryDto[]>([]);
  readonly loading = signal(true);
  readonly historyLoading = signal(false);
  readonly tab = signal<'catalog' | 'history'>('catalog');
  readonly boardFilter = signal('');
  readonly classFilter = signal('');
  readonly subjectFilter = signal('');
  readonly copied = signal(false);

  readonly visibleSubjects = computed(() => {
    const b = this.boardFilter();
    const c = this.classFilter();
    return this.subjects().filter(
      (s) => (!b || s.boardId === b) && (!c || s.classLevelId === c),
    );
  });

  readonly filteredCatalog = computed(() => {
    const b = this.boardFilter();
    const c = this.classFilter();
    const s = this.subjectFilter();
    return this.catalog().filter(
      (item) =>
        (!b || item.boardId === b) &&
        (!c || item.classLevelId === c) &&
        (!s || item.subjectId === s),
    );
  });

  constructor() {
    forkJoin({
      boards: this.api.getBoards(),
      classes: this.api.getClasses(),
      subjects: this.api.getSubjects(),
      catalog: this.api.getCatalog({ studentId: this.profile.studentId() }),
      attempts: this.api.getStudentAttempts(this.profile.studentId()),
    }).subscribe({
      next: (res) => {
        this.boards.set(res.boards);
        this.classes.set(res.classes);
        this.subjects.set(res.subjects);
        this.catalog.set(res.catalog);
        this.attempts.set(res.attempts);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  onBoardChange(value: string): void {
    this.boardFilter.set(value);
    this.subjectFilter.set('');
  }

  onClassChange(value: string): void {
    this.classFilter.set(value);
    this.subjectFilter.set('');
  }

  clearFilters(): void {
    this.boardFilter.set('');
    this.classFilter.set('');
    this.subjectFilter.set('');
  }

  difficultyLabel(value: number): string {
    return ['Easy', 'Medium', 'Hard'][value] ?? 'Mixed';
  }

  startSet(item: StudentCatalogItemDto): void {
    void this.router.navigate(['/student/test', item.id]);
  }

  openHistory(): void {
    this.tab.set('history');
    this.historyLoading.set(true);
    this.api.getStudentAttempts(this.profile.studentId()).subscribe({
      next: (list) => {
        this.attempts.set(list);
        this.historyLoading.set(false);
      },
      error: () => this.historyLoading.set(false),
    });
  }

  copyStudentId(): void {
    const id = this.profile.studentId();
    if (navigator.clipboard) {
      void navigator.clipboard.writeText(id);
    }
    this.copied.set(true);
    setTimeout(() => this.copied.set(false), 1800);
  }

  signOut(): void {
    this.auth.logout();
    void this.router.navigateByUrl('/student/login');
  }
}
