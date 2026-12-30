import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, OnDestroy, OnInit, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { SurveyModule } from 'survey-angular-ui';
import { Model } from 'survey-core';
import {
  JsonValue,
  QuestionType,
  StudentAnswerSubmissionDto,
  StudentSurveyDto,
  StudentSurveyQuestionDto,
} from '../../core/models/application-dtos';
import { StudentApiService } from '../../core/services/student-api.service';
import { StudentProfileService } from '../../core/services/student-profile.service';
import { GsapFeedbackService } from '../../shared/services/gsap-feedback.service';
import {
  ACCEPT_UPLOAD_ATTR,
  formatFileSize,
  validateUploadFile,
} from './student-helpers';

interface QueuedFile {
  id: string;
  file: File;
  questionId: string | null;
  questionLabel: string;
}

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, SurveyModule],
  selector: 'app-student-test-runner',
  template: `
    <main class="runner-page">
      <header class="runner-bar">
        <a routerLink="/student" class="back-link">← Back to sets</a>
        <div class="bar-meta">
          @if (survey(); as s) {
            <span class="paper-pill">{{ s.boardName }} · {{ s.className }} · {{ s.subjectName }}</span>
          }
          @if (remainingSeconds() !== null) {
            <span class="timer" [class.low]="(remainingSeconds() ?? 999) < 120">
              ⏱ {{ formattedTimer() }}
            </span>
          }
        </div>
      </header>

      @if (loading()) {
        <div class="state-card">Loading your test paper…</div>
      } @else if (loadError()) {
        <div class="state-card error">
          <strong>Could not load test paper</strong>
          <p>{{ loadError() }}</p>
          <a routerLink="/student" class="btn secondary">Back to practice sets</a>
        </div>
      } @else if (survey(); as s) {
        <section #runnerCard class="runner-card">
          <div class="paper-head">
            <div>
              <div class="eyebrow">
                {{ s.hasTheoreticalQuestions ? 'MIXED TEST PAPER' : 'PRACTICE TEST' }}
              </div>
              <h1>{{ s.title }}</h1>
              @if (s.description) {
                <p>{{ s.description }}</p>
              }
            </div>
            <div class="paper-stats">
              <span><strong>{{ s.questions.length }}</strong> questions</span>
              @if (s.theoreticalQuestionCount > 0) {
                <span class="written-pill">{{ s.theoreticalQuestionCount }} written</span>
              }
              <span>Pass: <strong>{{ s.passingThresholdPercent }}%</strong></span>
            </div>
          </div>

          <div class="helper-strip">
            <div class="helper-info">
              <span class="q-badge">Q{{ activeQuestionIndex() + 1 }} / {{ s.questions.length }}</span>
              @if (activeQuestion(); as aq) {
                <span class="skill-chip">{{ aq.skillTagName }}</span>
              }
            </div>
            <div class="helper-actions">
              <button type="button" class="tool-btn" (click)="toggleReadAloud()">
                {{ speaking() ? '⏹ Stop reading' : '🔊 Read aloud' }}
              </button>
              @if (activeQuestion()?.hintText) {
                <button type="button" class="tool-btn hint" (click)="showHintForActive()">
                  {{ hintVisible() ? 'Hide hint' : '💡 Hint' }}
                </button>
              }
            </div>
          </div>

          @if (hintVisible() && activeQuestion()?.hintText) {
            <div class="hint-banner" role="note">
              <strong>Hint:</strong> {{ activeQuestion()?.hintText }}
            </div>
          }

          @if (activeQuestion()?.imageUrl) {
            <figure class="question-media">
              <img [src]="activeQuestion()!.imageUrl!" [alt]="activeQuestion()!.promptText" />
            </figure>
          }

          <div class="survey-wrap">
            @if (surveyModel(); as model) {
              <survey [model]="model"></survey>
            }
          </div>

          @if (s.allowsFileUpload || s.hasTheoreticalQuestions) {
            <section class="upload-section" aria-label="Upload theoretical answer files">
              <div class="upload-head">
                <div>
                  <div class="eyebrow">WRITTEN &amp; THEORETICAL ANSWERS</div>
                  <h2>Upload your answer sheet or photos</h2>
                  <p>
                    Answered theoretical questions on paper or drew a picture? Attach clear photos or documents here
                    (PDF, JPG, PNG, WEBP, DOC, DOCX, TXT · max 10 MB each).
                  </p>
                </div>
              </div>

              @if (theoreticalQuestions().length > 0) {
                <div class="theo-list">
                  @for (q of theoreticalQuestions(); track q.id) {
                    <div class="theo-item">
                      <div class="theo-copy">
                        <span class="theo-label">Q{{ q.displayOrder }} · {{ q.points }} pt{{ q.points === 1 ? '' : 's' }} · Written</span>
                        <strong>{{ q.promptText }}</strong>
                        @if (filesForQuestion(q.id).length > 0) {
                          <div class="file-chips">
                            @for (item of filesForQuestion(q.id); track item.id) {
                              <span class="file-chip">
                                📎 {{ item.file.name }} <small>({{ formatSize(item.file.size) }})</small>
                                <button type="button" aria-label="Remove file" (click)="removeQueuedFile(item.id)">×</button>
                              </span>
                            }
                          </div>
                        }
                      </div>
                      <label class="attach-btn">
                        + Attach file
                        <input
                          type="file"
                          multiple
                          [attr.accept]="acceptAttr"
                          (change)="onFilesSelected($event, q.id)"
                        />
                      </label>
                    </div>
                  }
                </div>
              }

              <div
                class="dropzone"
                [class.dragging]="dragging()"
                (dragover)="onDragOver($event)"
                (dragleave)="dragging.set(false)"
                (drop)="onDrop($event)"
              >
                <span class="drop-icon">⇧</span>
                <strong>Upload full paper answer sheet (optional)</strong>
                <small>Drag &amp; drop files here or click to browse · Multiple pages supported</small>
                <label class="btn secondary browse-btn">
                  Choose file(s)
                  <input
                    type="file"
                    multiple
                    [attr.accept]="acceptAttr"
                    (change)="onFilesSelected($event, null)"
                  />
                </label>
              </div>

              @if (generalFiles().length > 0) {
                <div class="file-chips general-chips">
                  @for (item of generalFiles(); track item.id) {
                    <span class="file-chip">
                      📄 {{ item.file.name }} <small>({{ formatSize(item.file.size) }})</small>
                      <button type="button" aria-label="Remove file" (click)="removeQueuedFile(item.id)">×</button>
                    </span>
                  }
                </div>
              }

              @if (uploadError()) {
                <div class="inline-error" role="alert">{{ uploadError() }}</div>
              }
            </section>
          }

          @if (submitError()) {
            <div class="inline-error submit-err" role="alert">{{ submitError() }}</div>
          }

          <footer class="submit-footer">
            <div class="submit-summary">
              <span>{{ answeredObjectiveCount() }}/{{ s.objectiveQuestionCount }} multiple-choice answered</span>
              @if (queuedFiles().length > 0) {
                <span> · {{ queuedFiles().length }} file{{ queuedFiles().length === 1 ? '' : 's' }} attached</span>
              }
            </div>
            <button
              type="button"
              class="btn primary"
              [disabled]="submitting()"
              (click)="submitTest()"
            >
              {{ submitting() ? submitStatus() : 'Submit Test' }}
            </button>
          </footer>
        </section>
      }
    </main>
  `,
  styles: `
    :host { display: block; min-height: 100vh; background: #f4f8f6; }
    .runner-page { max-width: 960px; margin: auto; padding: 20px 20px 72px; }
    .runner-bar { display: flex; align-items: center; justify-content: space-between; gap: 12px; flex-wrap: wrap; margin-bottom: 16px; }
    .back-link { color: #2f705b; font-size: 13px; font-weight: 700; }
    .bar-meta { display: flex; align-items: center; gap: 8px; }
    .paper-pill { padding: 5px 10px; border-radius: 999px; background: #fff; border: 1px solid #d9e7e1; color: #36596d; font-size: 11px; font-weight: 600; }
    .timer { padding: 5px 11px; border-radius: 999px; background: #e6f5ee; color: #1f5c4a; font-size: 12px; font-weight: 800; font-variant-numeric: tabular-nums; }
    .timer.low { background: #fff0ee; color: #a63d34; }
    .runner-card, .state-card { background: #fff; border: 1px solid #e0ece7; border-radius: 16px; padding: 24px; box-shadow: 0 8px 24px #1f3c3308; }
    .state-card { text-align: center; padding: 40px 24px; color: #5f7a85; }
    .state-card.error strong { display: block; color: #a1443a; margin-bottom: 6px; }
    .paper-head { display: flex; justify-content: space-between; align-items: flex-start; gap: 16px; flex-wrap: wrap; padding-bottom: 16px; border-bottom: 1px solid #ebf2ef; }
    .eyebrow { color: #4d8f79; font-size: 9px; font-weight: 800; letter-spacing: 1.4px; }
    .paper-head h1 { margin: 6px 0 4px; color: #1c3f57; font-size: 22px; }
    .paper-head p { margin: 0; color: #677f8b; font-size: 12px; line-height: 1.5; max-width: 600px; }
    .paper-stats { display: flex; gap: 8px; flex-wrap: wrap; align-items: center; font-size: 11px; color: #52707c; }
    .paper-stats > span { padding: 5px 9px; border-radius: 999px; background: #f2f7f5; }
    .written-pill { background: #fff3df !important; color: #9c6211; font-weight: 700; }
    .helper-strip { display: flex; align-items: center; justify-content: space-between; gap: 10px; flex-wrap: wrap; margin: 14px 0 10px; padding: 10px 12px; background: #f7fbf9; border-radius: 10px; }
    .helper-info, .helper-actions { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; }
    .q-badge { font-size: 11px; font-weight: 800; color: #20455c; }
    .skill-chip { font-size: 10px; font-weight: 700; padding: 3px 8px; border-radius: 999px; background: #e6f5ee; color: #2d745a; }
    .tool-btn { border: 1px solid #d4e6de; background: #fff; color: #28574a; border-radius: 8px; padding: 6px 10px; font-size: 11px; font-weight: 700; }
    .tool-btn.hint { border-color: #f0d7a6; color: #8c6018; background: #fffaf0; }
    .hint-banner { margin-bottom: 12px; padding: 10px 14px; border-radius: 10px; background: #fff8e8; border: 1px solid #f0dfb4; color: #7a5417; font-size: 12px; }
    .question-media { margin: 8px 0 14px; text-align: center; }
    .question-media img { max-width: 100%; max-height: 260px; border-radius: 10px; border: 1px solid #e1ece7; }
    .survey-wrap { margin-top: 6px; }
    .upload-section { margin-top: 22px; padding-top: 20px; border-top: 1px solid #e6efeb; }
    .upload-head h2 { margin: 5px 0; color: #1d4057; font-size: 17px; }
    .upload-head p { margin: 0 0 14px; color: #677f8b; font-size: 12px; line-height: 1.5; }
    .theo-list { display: grid; gap: 10px; margin-bottom: 14px; }
    .theo-item { display: flex; justify-content: space-between; align-items: flex-start; gap: 12px; padding: 13px 14px; background: #fcfaf5; border: 1px solid #efe3c7; border-radius: 11px; }
    .theo-copy { flex: 1; min-width: 0; }
    .theo-label { display: block; font-size: 10px; font-weight: 800; color: #9c6211; margin-bottom: 4px; }
    .theo-copy strong { display: block; color: #2b4355; font-size: 12px; line-height: 1.45; }
    .attach-btn { position: relative; overflow: hidden; flex-shrink: 0; display: inline-flex; align-items: center; padding: 7px 11px; border-radius: 8px; background: #fff; border: 1px solid #d9c394; color: #7e5210; font-size: 11px; font-weight: 700; cursor: pointer; }
    .attach-btn input, .browse-btn input { position: absolute; inset: 0; opacity: 0; cursor: pointer; }
    .dropzone { border: 1.5px dashed #9fc5b6; border-radius: 12px; background: #f6fbf8; padding: 22px 16px; text-align: center; display: grid; justify-items: center; gap: 6px; transition: border-color .15s, background .15s; }
    .dropzone.dragging { border-color: #2f8b6d; background: #e9f6f0; }
    .drop-icon { font-size: 24px; color: #36876b; }
    .dropzone strong { color: #21455c; font-size: 13px; }
    .dropzone small { color: #6c838e; font-size: 11px; }
    .browse-btn { position: relative; overflow: hidden; margin-top: 6px; cursor: pointer; display: inline-block; }
    .file-chips { display: flex; flex-wrap: wrap; gap: 7px; margin-top: 9px; }
    .general-chips { margin-top: 12px; }
    .file-chip { display: inline-flex; align-items: center; gap: 6px; padding: 5px 10px; border-radius: 999px; background: #e7f3ff; color: #225a8c; font-size: 11px; font-weight: 600; }
    .file-chip small { color: #4d78a0; font-weight: 400; }
    .file-chip button { border: 0; background: transparent; color: #225a8c; font-size: 14px; font-weight: 800; padding: 0 2px; line-height: 1; }
    .inline-error { margin-top: 10px; padding: 10px 12px; border-radius: 9px; background: #fff0ee; color: #a13f36; font-size: 12px; }
    .submit-err { margin-top: 16px; }
    .submit-footer { margin-top: 22px; padding-top: 16px; border-top: 1px solid #e6efeb; display: flex; align-items: center; justify-content: space-between; gap: 12px; flex-wrap: wrap; }
    .submit-summary { font-size: 12px; color: #5f7a85; font-weight: 600; }
    .btn { border: 0; border-radius: 10px; padding: 11px 20px; font-size: 13px; font-weight: 800; }
    .btn.primary { background: #267861; color: #fff; box-shadow: 0 6px 16px #2678612c; }
    .btn.primary:disabled { opacity: .6; cursor: wait; }
    .btn.secondary { background: #fff; color: #2b5446; border: 1px solid #cfe3da; }
    @media (max-width: 640px) { .theo-item { flex-direction: column; } .runner-card { padding: 16px; } .submit-footer { flex-direction: column; align-items: stretch; } .btn.primary { width: 100%; } }
  `,
})
export class StudentTestRunnerComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(StudentApiService);
  private readonly profile = inject(StudentProfileService);
  private readonly gsap = inject(GsapFeedbackService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly runnerCard = viewChild<ElementRef<HTMLElement>>('runnerCard');

  readonly QuestionType = QuestionType;
  readonly acceptAttr = ACCEPT_UPLOAD_ATTR;

  readonly loading = signal(true);
  readonly loadError = signal('');
  readonly survey = signal<StudentSurveyDto | null>(null);
  readonly surveyModel = signal<Model | null>(null);
  readonly activeQuestionIndex = signal(0);
  readonly hintVisible = signal(false);
  readonly speaking = signal(false);
  readonly remainingSeconds = signal<number | null>(null);
  readonly queuedFiles = signal<QueuedFile[]>([]);
  readonly dragging = signal(false);
  readonly uploadError = signal('');
  readonly submitError = signal('');
  readonly submitting = signal(false);
  readonly submitStatus = signal('Submitting…');
  readonly surveyDataTick = signal(0);

  private readonly timeSpentMs = new Map<string, number>();
  private readonly hintsUsed = new Set<string>();
  private activeStartedAt = Date.now();
  private timerHandle: ReturnType<typeof setInterval> | null = null;

  readonly activeQuestion = computed<StudentSurveyQuestionDto | null>(() => {
    const s = this.survey();
    if (!s || s.questions.length === 0) return null;
    const idx = Math.min(Math.max(0, this.activeQuestionIndex()), s.questions.length - 1);
    return s.questions[idx];
  });

  readonly theoreticalQuestions = computed(() =>
    (this.survey()?.questions ?? []).filter((q) => q.type === QuestionType.Theoretical),
  );

  readonly generalFiles = computed(() =>
    this.queuedFiles().filter((f) => f.questionId === null),
  );

  readonly formattedTimer = computed(() => {
    const sec = this.remainingSeconds();
    if (sec === null) return '';
    const m = Math.floor(sec / 60);
    const s = sec % 60;
    return `${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')}`;
  });

  readonly answeredObjectiveCount = computed(() => {
    this.surveyDataTick();
    const s = this.survey();
    const model = this.surveyModel();
    if (!s || !model) return 0;
    const data = (model.data ?? {}) as Record<string, unknown>;
    return s.questions.filter((q) => {
      if (q.type !== QuestionType.MultipleChoice) return false;
      const val = data[q.surveyElementName];
      return val !== undefined && val !== null && val !== '';
    }).length;
  });

  ngOnInit(): void {
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const setId = params.get('questionSetId');
      if (!setId) {
        this.loadError.set('Missing question set ID.');
        this.loading.set(false);
        return;
      }
      this.loadSurvey(setId);
    });
  }

  ngOnDestroy(): void {
    this.stopTimer();
    this.stopSpeaking();
  }

  filesForQuestion(questionId: string): QueuedFile[] {
    return this.queuedFiles().filter((f) => f.questionId === questionId);
  }

  formatSize(bytes: number): string {
    return formatFileSize(bytes);
  }

  showHintForActive(): void {
    const q = this.activeQuestion();
    if (!q) return;
    if (!this.hintVisible()) {
      this.hintsUsed.add(q.id);
    }
    this.hintVisible.update((v) => !v);
  }

  toggleReadAloud(): void {
    if (typeof window === 'undefined' || !('speechSynthesis' in window)) return;
    if (this.speaking()) {
      this.stopSpeaking();
      return;
    }
    const q = this.activeQuestion();
    if (!q) return;
    const text = this.hintVisible() && q.hintText ? `${q.promptText}. Hint: ${q.hintText}` : q.promptText;
    const utterance = new SpeechSynthesisUtterance(text);
    utterance.rate = 0.92;
    utterance.onend = () => this.speaking.set(false);
    utterance.onerror = () => this.speaking.set(false);
    this.speaking.set(true);
    window.speechSynthesis.cancel();
    window.speechSynthesis.speak(utterance);
  }

  onFilesSelected(event: Event, questionId: string | null): void {
    const input = event.target as HTMLInputElement;
    if (!input.files || input.files.length === 0) return;
    this.addFiles(Array.from(input.files), questionId);
    input.value = '';
  }

  onDragOver(event: DragEvent): void {
    event.preventDefault();
    this.dragging.set(true);
  }

  onDrop(event: DragEvent): void {
    event.preventDefault();
    this.dragging.set(false);
    const files = event.dataTransfer?.files;
    if (files && files.length > 0) {
      this.addFiles(Array.from(files), null);
    }
  }

  removeQueuedFile(id: string): void {
    this.queuedFiles.update((list) => list.filter((item) => item.id !== id));
  }

  async submitTest(): Promise<void> {
    const s = this.survey();
    const model = this.surveyModel();
    if (!s || !model || this.submitting()) return;

    this.flushActiveTime();
    this.submitError.set('');

    const data = (model.data ?? {}) as Record<string, JsonValue>;
    const unansweredObjective = s.questions.filter((q) => {
      if (q.type !== QuestionType.MultipleChoice) return false;
      const val = data[q.surveyElementName];
      return val === undefined || val === null || val === '';
    });

    if (unansweredObjective.length > 0) {
      this.submitError.set(
        `Please answer all multiple-choice questions before submitting (${unansweredObjective.length} remaining).`,
      );
      return;
    }

    const totalElapsedFallback = Math.max(1000, Date.now() - this.activeStartedAt);
    const answers: StudentAnswerSubmissionDto[] = s.questions.map((q) => {
      const raw = data[q.surveyElementName];
      const answer: JsonValue =
        raw === undefined ? (q.type === QuestionType.Theoretical ? '' : null) : raw;
      const spent = this.timeSpentMs.get(q.id) ?? Math.round(totalElapsedFallback / Math.max(1, s.questions.length));
      return {
        questionId: q.id,
        answer,
        timeSpentMs: Math.max(0, Math.round(spent)),
        hintUsed: this.hintsUsed.has(q.id),
      };
    });

    this.submitting.set(true);
    this.submitStatus.set('Saving your answers…');
    this.stopTimer();
    this.stopSpeaking();

    try {
      const result = await firstValueFrom(
        this.api.submitAttempt({
          studentId: this.profile.studentId(),
          studentDisplayName: this.profile.displayName() || null,
          questionSetId: s.questionSetId,
          answers,
        }),
      );

      const files = this.queuedFiles();
      const failedUploads: string[] = [];
      for (let i = 0; i < files.length; i++) {
        const queued = files[i];
        this.submitStatus.set(`Uploading file ${i + 1} of ${files.length}…`);
        try {
          await firstValueFrom(
            this.api.uploadAttachment(result.attemptId, queued.file, queued.questionId),
          );
        } catch {
          failedUploads.push(queued.file.name);
        }
      }

      await this.router.navigate(['/student/attempts', result.attemptId], {
        state: failedUploads.length > 0 ? { failedUploads } : undefined,
      });
    } catch {
      this.submitting.set(false);
      this.submitStatus.set('Submit Test');
      this.submitError.set('Your test could not be submitted right now. Please check your connection and try again.');
    }
  }

  private loadSurvey(questionSetId: string): void {
    this.loading.set(true);
    this.loadError.set('');
    this.api.getSurvey(questionSetId, this.profile.studentId()).subscribe({
      next: (survey) => {
        this.survey.set(survey);
        const model = new Model(survey.survey);
        model.showCompleteButton = false;
        model.showCompletedPage = false;

        model.onValueChanged.add((sender, options) => {
          this.surveyDataTick.update((n) => n + 1);
          const idx = survey.questions.findIndex((q) => q.surveyElementName === options.name);
          if (idx >= 0) {
            this.switchActiveQuestion(idx);
          }
          void sender;
        });

        model.onCurrentPageChanged.add((sender) => {
          const firstQuestion = sender.currentPage?.questions?.[0];
          if (firstQuestion) {
            const idx = survey.questions.findIndex((q) => q.surveyElementName === firstQuestion.name);
            if (idx >= 0) this.switchActiveQuestion(idx);
          }
        });

        model.onComplete.add(() => {
          void this.submitTest();
        });

        this.surveyModel.set(model);
        this.activeQuestionIndex.set(0);
        this.activeStartedAt = Date.now();
        this.startTimer(survey.timeLimitMinutes);
        this.loading.set(false);
        setTimeout(() => {
          const el = this.runnerCard()?.nativeElement;
          if (el) this.gsap.enter(el);
        });
      },
      error: () => {
        this.loadError.set('This question set is unavailable or not yet published.');
        this.loading.set(false);
      },
    });
  }

  private addFiles(files: File[], questionId: string | null): void {
    this.uploadError.set('');
    const errors: string[] = [];
    const additions: QueuedFile[] = [];
    const questionLabel = questionId
      ? `Q${this.survey()?.questions.find((q) => q.id === questionId)?.displayOrder ?? ''}`
      : 'Answer Sheet';

    for (const file of files) {
      const error = validateUploadFile(file);
      if (error) {
        errors.push(error);
        continue;
      }
      additions.push({
        id: `${Date.now()}-${Math.random().toString(36).slice(2)}`,
        file,
        questionId,
        questionLabel,
      });
    }

    if (additions.length > 0) {
      this.queuedFiles.update((list) => [...list, ...additions]);
    }
    if (errors.length > 0) {
      this.uploadError.set(errors.join(' '));
    }
  }

  private switchActiveQuestion(nextIndex: number): void {
    if (nextIndex === this.activeQuestionIndex()) return;
    this.flushActiveTime();
    this.activeQuestionIndex.set(nextIndex);
    this.hintVisible.set(false);
    this.activeStartedAt = Date.now();
    this.stopSpeaking();
  }

  private flushActiveTime(): void {
    const q = this.activeQuestion();
    if (!q) return;
    const delta = Math.max(0, Date.now() - this.activeStartedAt);
    this.timeSpentMs.set(q.id, (this.timeSpentMs.get(q.id) ?? 0) + delta);
    this.activeStartedAt = Date.now();
  }

  private startTimer(minutes: number | null): void {
    this.stopTimer();
    if (!minutes || minutes <= 0) {
      this.remainingSeconds.set(null);
      return;
    }
    this.remainingSeconds.set(minutes * 60);
    this.timerHandle = setInterval(() => {
      const current = this.remainingSeconds();
      if (current === null) return;
      if (current <= 1) {
        this.remainingSeconds.set(0);
        this.stopTimer();
        return;
      }
      this.remainingSeconds.set(current - 1);
    }, 1000);
  }

  private stopTimer(): void {
    if (this.timerHandle) {
      clearInterval(this.timerHandle);
      this.timerHandle = null;
    }
  }

  private stopSpeaking(): void {
    if (typeof window !== 'undefined' && 'speechSynthesis' in window) {
      window.speechSynthesis.cancel();
    }
    this.speaking.set(false);
  }
}
