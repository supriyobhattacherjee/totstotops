import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, OnInit, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import {
  AnswerFlag,
  AttemptAttachmentDto,
  AttemptResultDto,
  JsonValue,
  QuestionType,
} from '../../core/models/application-dtos';
import { StudentApiService } from '../../core/services/student-api.service';
import { GsapFeedbackService } from '../../shared/services/gsap-feedback.service';
import {
  ACCEPT_UPLOAD_ATTR,
  formatDuration,
  formatFileSize,
  validateUploadFile,
} from './student-helpers';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DatePipe, RouterLink],
  selector: 'app-student-result',
  template: `
    <main class="result-page">
      <header class="topbar">
        <a routerLink="/student" class="back-link">← Back to practice sets</a>
        <a routerLink="/parent-dashboard" class="parent-link">View Parent Dashboard →</a>
      </header>

      @if (loading()) {
        <div class="card empty">Loading your test results…</div>
      } @else if (error()) {
        <div class="card empty error">{{ error() }}</div>
      } @else if (result(); as r) {
        @if (failedUploadNames().length > 0) {
          <div class="warn-banner" role="alert">
            <strong>Some files did not finish uploading:</strong> {{ failedUploadNames().join(', ') }}.
            You can upload them again in the Uploaded Files section below.
          </div>
        }

        <section #hero class="hero-card" [class.passed]="r.isPassed && !r.requiresManualReview" [class.pending]="r.requiresManualReview">
          <div class="hero-copy">
            <div class="eyebrow">{{ r.boardName }} · {{ r.className }} · {{ r.subjectName }}</div>
            <h1>{{ r.questionSetTitle }}</h1>
            <p class="subtitle">Completed {{ r.completedAt | date:'medium' }}</p>
            <div class="hero-badges">
              @if (r.requiresManualReview) {
                <span class="pill pending">⏳ {{ r.pendingReviewCount }} written answer{{ r.pendingReviewCount === 1 ? '' : 's' }} pending teacher review</span>
              } @else if (r.isPassed) {
                <span class="pill pass">★ Great job! You passed!</span>
              } @else {
                <span class="pill retry">Keep practicing — you're getting stronger!</span>
              }
              <span class="pill neutral">Avg {{ duration(r.averageTimePerQuestionMs) }}/question</span>
            </div>
          </div>
          <div class="score-box">
            @if (r.totalPoints > 0) {
              <strong>{{ r.scorePercent }}%</strong>
              <small>{{ r.earnedPoints }}/{{ r.totalPoints }} auto-graded pts</small>
            } @else {
              <strong>Pending</strong>
              <small>Awaiting review</small>
            }
          </div>
        </section>

        @if (r.recommendation) {
          <section class="card rec-card" [class.booster]="r.recommendation === 'Booster Set'">
            <div>
              <span class="eyebrow">RECOMMENDED NEXT STEP</span>
              <strong>{{ r.recommendation === 'Booster Set' ? 'Try the Booster Practice Set' : 'Ready for the next challenge!' }}</strong>
              <p>
                {{ r.recommendation === 'Booster Set'
                  ? 'A quick warm-up booster will help strengthen the tricky skills before retrying.'
                  : 'You mastered this set well. Keep up the awesome work!' }}
              </p>
            </div>
            @if (r.recommendedQuestionSetId) {
              <a [routerLink]="['/student/test', r.recommendedQuestionSetId]" class="btn primary">
                Start {{ r.recommendation }} →
              </a>
            } @else {
              <a routerLink="/student" class="btn secondary">Choose Next Set</a>
            }
          </section>
        }

        @if (r.allowsFileUpload || r.attachments.length > 0 || r.requiresManualReview) {
          <section class="card">
            <div class="card-head">
              <div>
                <h2>Uploaded answer files</h2>
                <p>Photos or documents attached for theoretical / written questions.</p>
              </div>
              <label class="btn secondary upload-more">
                {{ uploading() ? 'Uploading…' : '+ Upload file' }}
                <input
                  type="file"
                  multiple
                  [attr.accept]="acceptAttr"
                  [disabled]="uploading()"
                  (change)="onUploadMore($event)"
                />
              </label>
            </div>

            @if (uploadError()) {
              <div class="inline-error" role="alert">{{ uploadError() }}</div>
            }

            @if (attachments().length === 0) {
              <p class="muted">No files uploaded yet. Attach a photo or PDF of your handwritten answer sheet anytime.</p>
            } @else {
              <div class="attachment-list">
                @for (file of attachments(); track file.id) {
                  <div class="attachment-row">
                    <div class="att-info">
                      <strong>📎 {{ file.originalFileName }}</strong>
                      <small>
                        {{ formatSize(file.fileSizeBytes) }}
                        · {{ file.uploadedAt | date:'short' }}
                        @if (file.questionPrompt) {
                          · For: {{ file.questionPrompt }}
                        } @else {
                          · Full answer sheet
                        }
                      </small>
                    </div>
                    <div class="att-actions">
                      <a class="btn-mini download" [href]="file.downloadUrl" target="_blank" rel="noopener">Download</a>
                      <button type="button" class="btn-mini delete" (click)="deleteAttachment(file)">Remove</button>
                    </div>
                  </div>
                }
              </div>
            }
          </section>
        }

        @if (r.masteryBreakdown.length > 0) {
          <section class="card">
            <h2>Skill breakdown</h2>
            <div class="skill-list">
              @for (skill of r.masteryBreakdown; track skill.skillTagId) {
                <div class="skill-row">
                  <div class="skill-copy">
                    <strong>{{ skill.skillTagName }}</strong>
                    <small>{{ skill.correctCount }}/{{ skill.questionCount }} correct · avg {{ duration(skill.averageTimeSpentMs) }}</small>
                  </div>
                  <div class="bar"><span [style.width.%]="skill.accuracyPercent" [class.low]="skill.accuracyPercent < 60"></span></div>
                  <strong class="pct">{{ skill.accuracyPercent }}%</strong>
                </div>
              }
            </div>
          </section>
        }

        <section class="card">
          <h2>Question review</h2>
          <div class="review-list">
            @for (ans of r.answers; track ans.questionId; let i = $index) {
              <article class="review-item" [class.correct]="!ans.requiresManualReview && ans.isCorrect" [class.wrong]="!ans.requiresManualReview && !ans.isCorrect" [class.written]="ans.requiresManualReview">
                <div class="review-head">
                  <span class="q-num">Q{{ i + 1 }}</span>
                  <span class="status-tag">
                    @if (ans.requiresManualReview) {
                      Written · Pending Review
                    } @else if (ans.isCorrect) {
                      ✓ Correct
                    } @else {
                      ✗ Needs Review
                    }
                  </span>
                  @if (ans.flag === AnswerFlag.LikelyGuessed) {
                    <span class="flag-tag">Quick guess</span>
                  } @else if (ans.flag === AnswerFlag.NeedsConceptualHelp) {
                    <span class="flag-tag">Took extra time</span>
                  }
                  @if (ans.hintUsed) {
                    <span class="flag-tag hint">Hint used</span>
                  }
                  <span class="time-tag">{{ duration(ans.timeSpentMs) }}</span>
                </div>
                <p class="prompt">{{ ans.promptText }}</p>
                @if (ans.requiresManualReview) {
                  <div class="answer-detail">
                    <strong>Your written answer:</strong>
                    <span>{{ formatAnswer(ans.submittedAnswer) || 'No typed text (see uploaded file above).' }}</span>
                  </div>
                } @else {
                  <div class="answer-detail">
                    <span><strong>Your answer:</strong> {{ formatAnswer(ans.submittedAnswer) }}</span>
                    @if (!ans.isCorrect) {
                      <span><strong>Correct answer:</strong> {{ formatAnswer(ans.correctAnswer) }}</span>
                    }
                  </div>
                }
                @if (ans.explanation) {
                  <p class="explanation">{{ ans.explanation }}</p>
                }
              </article>
            }
          </div>
        </section>
      }
    </main>
  `,
  styles: `
    :host { display: block; min-height: 100vh; background: #f4f8f6; }
    .result-page { max-width: 940px; margin: auto; padding: 24px 20px 72px; }
    .topbar { display: flex; justify-content: space-between; align-items: center; gap: 12px; margin-bottom: 16px; font-size: 12px; font-weight: 700; }
    .back-link { color: #2f705b; }
    .parent-link { color: #2f6282; }
    .warn-banner { margin-bottom: 14px; padding: 12px 15px; border-radius: 10px; background: #fff4df; border: 1px solid #efd5a1; color: #8c5a12; font-size: 12px; }
    .hero-card { display: flex; justify-content: space-between; align-items: center; gap: 20px; flex-wrap: wrap; padding: 26px; border-radius: 16px; background: linear-gradient(135deg, #e9f5f0, #f7fbf9); border: 1px solid #cbe6da; margin-bottom: 16px; }
    .hero-card.pending { background: linear-gradient(135deg, #fff6e6, #fffdf8); border-color: #f0d7a7; }
    .eyebrow { color: #4d8f79; font-size: 9px; font-weight: 800; letter-spacing: 1.4px; display: block; }
    .hero-card h1 { margin: 6px 0 4px; color: #1b3f57; font-size: 24px; }
    .subtitle { margin: 0; color: #677f8b; font-size: 12px; }
    .hero-badges { display: flex; flex-wrap: wrap; gap: 8px; margin-top: 12px; }
    .pill { padding: 5px 10px; border-radius: 999px; font-size: 11px; font-weight: 700; }
    .pill.pass { background: #d8f2e4; color: #1f6b4b; }
    .pill.pending { background: #ffeed0; color: #8f5b0d; }
    .pill.retry { background: #ffe9e6; color: #9d3f35; }
    .pill.neutral { background: #fff; color: #546f7b; border: 1px solid #dbe7e2; }
    .score-box { min-width: 128px; text-align: center; padding: 14px 18px; border-radius: 14px; background: #fff; border: 1px solid #d9ebe3; }
    .score-box strong { display: block; font-size: 28px; color: #1d4057; }
    .score-box small { display: block; margin-top: 4px; font-size: 10px; color: #6e8591; }
    .card { background: #fff; border: 1px solid #e1ede8; border-radius: 14px; padding: 20px 22px; margin-bottom: 14px; }
    .card h2 { margin: 0 0 6px; color: #1e4057; font-size: 16px; }
    .card-head { display: flex; justify-content: space-between; align-items: flex-start; gap: 12px; flex-wrap: wrap; margin-bottom: 12px; }
    .card-head p { margin: 0; color: #6d8490; font-size: 12px; }
    .rec-card { display: flex; justify-content: space-between; align-items: center; gap: 16px; flex-wrap: wrap; background: #f2f9f6; border-color: #c8e5d8; }
    .rec-card.booster { background: #f7f4fe; border-color: #ded4f7; }
    .rec-card strong { display: block; margin: 4px 0; color: #204258; font-size: 15px; }
    .rec-card p { margin: 0; color: #617a86; font-size: 12px; }
    .btn { border: 0; border-radius: 9px; padding: 10px 16px; font-size: 12px; font-weight: 800; display: inline-block; }
    .btn.primary { background: #267861; color: #fff; }
    .btn.secondary { background: #fff; border: 1px solid #cee1d9; color: #2a594a; }
    .upload-more { position: relative; overflow: hidden; cursor: pointer; }
    .upload-more input { position: absolute; inset: 0; opacity: 0; cursor: pointer; }
    .inline-error { margin-bottom: 10px; padding: 9px 12px; border-radius: 8px; background: #fff0ee; color: #a13f36; font-size: 12px; }
    .muted { color: #718794; font-size: 12px; margin: 0; }
    .attachment-list { display: grid; gap: 8px; }
    .attachment-row { display: flex; justify-content: space-between; align-items: center; gap: 12px; padding: 11px 13px; border-radius: 10px; background: #f7fafc; border: 1px solid #e1ebf1; flex-wrap: wrap; }
    .att-info strong { display: block; color: #204258; font-size: 12px; }
    .att-info small { display: block; margin-top: 3px; color: #6e8592; font-size: 10px; }
    .att-actions { display: flex; gap: 8px; }
    .btn-mini { border: 0; border-radius: 7px; padding: 6px 10px; font-size: 11px; font-weight: 700; }
    .btn-mini.download { background: #e7f3ff; color: #1e5c94; }
    .btn-mini.delete { background: #fff0ee; color: #a13f36; }
    .skill-list { display: grid; gap: 11px; margin-top: 10px; }
    .skill-row { display: flex; align-items: center; gap: 12px; }
    .skill-copy { width: 200px; flex-shrink: 0; }
    .skill-copy strong { display: block; color: #274459; font-size: 12px; }
    .skill-copy small { display: block; color: #768b96; font-size: 10px; }
    .bar { flex: 1; height: 8px; background: #eaf0ed; border-radius: 99px; overflow: hidden; }
    .bar span { display: block; height: 100%; background: #52ad89; border-radius: 99px; }
    .bar span.low { background: #e09c44; }
    .pct { width: 46px; text-align: right; color: #365f50; font-size: 12px; }
    .review-list { display: grid; gap: 10px; margin-top: 12px; }
    .review-item { padding: 14px; border-radius: 11px; border: 1px solid #e4ece9; background: #fbfdfc; }
    .review-item.correct { border-left: 4px solid #4ca683; }
    .review-item.wrong { border-left: 4px solid #d9756a; background: #fffaf9; }
    .review-item.written { border-left: 4px solid #d89b3c; background: #fffcf6; }
    .review-head { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; font-size: 10px; font-weight: 700; margin-bottom: 6px; }
    .q-num { color: #22445c; }
    .status-tag { color: #366151; }
    .review-item.wrong .status-tag { color: #a13f36; }
    .review-item.written .status-tag { color: #9c6211; }
    .flag-tag { padding: 2px 7px; border-radius: 999px; background: #fff1e0; color: #8c5a12; }
    .flag-tag.hint { background: #eef4fb; color: #39658e; }
    .time-tag { margin-left: auto; color: #7a909b; }
    .prompt { margin: 0 0 8px; color: #1f4057; font-size: 13px; font-weight: 600; }
    .answer-detail { display: flex; flex-wrap: wrap; gap: 14px; font-size: 12px; color: #476272; }
    .explanation { margin: 8px 0 0; font-size: 11px; color: #5c7682; font-style: italic; }
    .empty { text-align: center; color: #67808b; padding: 36px; }
    .empty.error { color: #a13f36; }
    @media (max-width: 640px) { .skill-copy { width: 130px; } }
  `,
})
export class StudentResultComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(StudentApiService);
  private readonly gsap = inject(GsapFeedbackService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly hero = viewChild<ElementRef<HTMLElement>>('hero');

  readonly AnswerFlag = AnswerFlag;
  readonly QuestionType = QuestionType;
  readonly acceptAttr = ACCEPT_UPLOAD_ATTR;

  readonly loading = signal(true);
  readonly error = signal('');
  readonly result = signal<AttemptResultDto | null>(null);
  readonly attachments = signal<AttemptAttachmentDto[]>([]);
  readonly uploading = signal(false);
  readonly uploadError = signal('');
  readonly failedUploadNames = signal<string[]>([]);

  ngOnInit(): void {
    const state = history.state as { failedUploads?: string[] } | undefined;
    if (Array.isArray(state?.failedUploads)) {
      this.failedUploadNames.set(state.failedUploads);
    }

    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const attemptId = params.get('attemptId');
      if (!attemptId) {
        this.error.set('Missing attempt ID.');
        this.loading.set(false);
        return;
      }
      this.loadAttempt(attemptId);
    });
  }

  duration(ms: number): string {
    return formatDuration(ms);
  }

  formatSize(bytes: number): string {
    return formatFileSize(bytes);
  }

  formatAnswer(value: JsonValue): string {
    if (value === null || value === undefined) return '';
    if (typeof value === 'string') return value;
    return JSON.stringify(value);
  }

  onUploadMore(event: Event): void {
    const input = event.target as HTMLInputElement;
    const r = this.result();
    if (!r || !input.files || input.files.length === 0) return;

    const files = Array.from(input.files);
    input.value = '';
    this.uploadError.set('');

    const validFiles: File[] = [];
    const errors: string[] = [];
    for (const file of files) {
      const err = validateUploadFile(file);
      if (err) errors.push(err);
      else validFiles.push(file);
    }
    if (errors.length > 0) this.uploadError.set(errors.join(' '));
    if (validFiles.length === 0) return;

    this.uploading.set(true);
    let completed = 0;
    for (const file of validFiles) {
      this.api.uploadAttachment(r.attemptId, file, null).subscribe({
        next: (created) => {
          this.attachments.update((list) => [...list, created]);
          this.failedUploadNames.update((names) => names.filter((n) => n !== file.name));
          completed++;
          if (completed === validFiles.length) this.uploading.set(false);
        },
        error: () => {
          this.uploadError.set(`Failed to upload "${file.name}". Please try again.`);
          completed++;
          if (completed === validFiles.length) this.uploading.set(false);
        },
      });
    }
  }

  deleteAttachment(file: AttemptAttachmentDto): void {
    const r = this.result();
    if (!r || !window.confirm(`Remove "${file.originalFileName}"?`)) return;
    this.api.deleteAttachment(r.attemptId, file.id).subscribe({
      next: () => this.attachments.update((list) => list.filter((a) => a.id !== file.id)),
      error: () => this.uploadError.set('Could not remove the file right now.'),
    });
  }

  private loadAttempt(attemptId: string): void {
    this.loading.set(true);
    this.error.set('');
    this.api.getAttempt(attemptId).subscribe({
      next: (res) => {
        this.result.set(res);
        this.attachments.set(res.attachments ?? []);
        this.loading.set(false);
        setTimeout(() => {
          const el = this.hero()?.nativeElement;
          if (el) this.gsap.enter(el);
        });
      },
      error: () => {
        this.error.set('Could not find this test attempt.');
        this.loading.set(false);
      },
    });
  }
}
