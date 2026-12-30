import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { SurveyModule } from 'survey-angular-ui';
import { Model } from 'survey-core';
import { Observable, forkJoin } from 'rxjs';
import {
  BoardDto,
  BulkImportQuestionItem,
  ClassLevelDto,
  CreateBoardRequest,
  CreateClassLevelRequest,
  CreateQuestionRequest,
  CreateQuestionSetRequest,
  CreateSkillTagRequest,
  CreateSubjectRequest,
  DifficultyLevel,
  EntityStatus,
  JsonValue,
  QuestionDto,
  QuestionOptionDto,
  QuestionSetDto,
  QuestionSetType,
  QuestionType,
  SkillTagDto,
  StudentDto,
  SubjectDto,
  UpdateBoardRequest,
  UpdateClassLevelRequest,
  UpdateQuestionRequest,
  UpdateQuestionSetRequest,
  UpdateSkillTagRequest,
  UpdateSubjectRequest,
} from '../../core/models/application-dtos';
import { AdminApiService } from '../../core/services/admin-api.service';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

type Resource = 'boards' | 'classes' | 'subjects' | 'skill-tags' | 'question-sets' | 'questions';
type CatalogItem = BoardDto | ClassLevelDto | SubjectDto | SkillTagDto | QuestionSetDto | QuestionDto;

interface EditorControls {
  code: FormControl<string>;
  name: FormControl<string>;
  description: FormControl<string>;
  grade: FormControl<number>;
  boardId: FormControl<string>;
  classLevelId: FormControl<string>;
  subjectId: FormControl<string>;
  displayOrder: FormControl<number>;
  title: FormControl<string>;
  difficulty: FormControl<number>;
  type: FormControl<number>;
  surveySchema: FormControl<string>;
  timeLimitMinutes: FormControl<number | null>;
  passingThresholdPercent: FormControl<number>;
  allowsFileUpload: FormControl<boolean>;
  questionSetId: FormControl<string>;
  skillTagId: FormControl<string>;
  questionType: FormControl<number>;
  promptText: FormControl<string>;
  imageUrl: FormControl<string>;
  audioUrl: FormControl<string>;
  surveyQuestion: FormControl<string>;
  hintText: FormControl<string>;
  explanationText: FormControl<string>;
  options: FormControl<string>;
  correctAnswer: FormControl<string>;
  points: FormControl<number>;
  status: FormControl<EntityStatus>;
}

const RESOURCE_LABELS: Record<Resource, { title: string; description: string }> = {
  boards: { title: 'Boards', description: 'Manage curriculum boards such as ICSE and CBSE.' },
  classes: { title: 'Classes', description: 'Set the grade levels available to students.' },
  subjects: { title: 'Subjects', description: 'Organize content by board, class and subject.' },
  'skill-tags': { title: 'Skill tags', description: 'Track the skills practiced by each question.' },
  'question-sets': { title: 'Question sets', description: 'Author, preview and publish student practice sets.' },
  questions: { title: 'Questions', description: 'Create questions and assign them to a set and skill.' },
};

const VALID_RESOURCES: Resource[] = ['boards', 'classes', 'subjects', 'skill-tags', 'question-sets', 'questions'];

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, SurveyModule, StatusBadgeComponent],
  selector: 'app-catalog-manager',
  template: `
    <div class="page-heading">
      <div>
        <div class="eyebrow">CURRICULUM / CONTENT</div>
        <h1>{{ pageTitle() }}</h1>
        <p>{{ pageDescription() }}</p>
      </div>
      <div class="heading-actions">
        @if (resource() === 'question-sets') {
          <button class="button secondary" type="button" (click)="openBulkImport()">⇧ Bulk import</button>
        }
        <button class="button primary" type="button" (click)="newItem()">+ Add {{ singularLabel() }}</button>
      </div>
    </div>

    <div class="summary-strip">
      <span class="summary-icon">{{ resourceIcon() }}</span>
      <span class="summary-copy"><strong>{{ items().length }} {{ pageTitle().toLowerCase() }}</strong><small>Managed from the connected curriculum API</small></span>
      <span class="api-pill"><i></i> Live data</span>
    </div>

    <section class="table-panel">
      <div class="table-head">
        <div><h2>{{ pageTitle() }} directory</h2><p>Select a record to edit its configuration.</p></div>
        <span class="count-pill">{{ items().length }} records</span>
      </div>
      <div class="table-scroll">
        <table>
          <thead><tr><th>NAME</th><th>CODE / DETAILS</th><th>STATUS</th><th class="actions-heading">ACTIONS</th></tr></thead>
          <tbody>
            @for (item of items(); track item.id) {
              <tr>
                <td><strong>{{ primaryText(item) }}</strong><small>{{ secondaryText(item) }}</small></td>
                <td><span class="code-chip">{{ detailText(item) }}</span></td>
                <td><app-status-badge [status]="item.status" /></td>
                <td class="row-actions">
                  @if (resource() === 'question-sets' && isQuestionSet(item)) {
                    <button class="text-action assign-action" type="button" (click)="openAssignModal(item)">
                      Assign students ({{ item.assignedStudentCount }})
                    </button>
                  }
                  @if (resource() === 'question-sets' && isQuestionSet(item) && item.status !== EntityStatus.Archived) {
                    <button class="text-action" type="button" (click)="togglePublished(item)">{{ item.status === EntityStatus.Published ? 'Set draft' : 'Publish' }}</button>
                  }
                  <button class="icon-action" type="button" aria-label="Edit" (click)="editItem(item)">✎</button>
                  <button class="icon-action delete" type="button" aria-label="Delete" (click)="deleteItem(item)">×</button>
                </td>
              </tr>
            } @empty {
              <tr><td class="empty-row" colspan="4"><span class="empty-icon">⌕</span><strong>No {{ pageTitle().toLowerCase() }} yet</strong><small>Add your first {{ singularLabel().toLowerCase() }} to start building the curriculum.</small><button class="button primary" type="button" (click)="newItem()">+ Add {{ singularLabel() }}</button></td></tr>
            }
          </tbody>
        </table>
      </div>
    </section>

    @if (editorOpen()) {
      <div class="modal-backdrop" (click)="closeEditor()">
        <section class="editor-modal" role="dialog" aria-modal="true" [attr.aria-label]="editorTitle()" (click)="$event.stopPropagation()">
          <header class="modal-head">
            <div><div class="eyebrow">CURRICULUM EDITOR</div><h2>{{ editorTitle() }}</h2></div>
            <button type="button" class="close-button" aria-label="Close editor" (click)="closeEditor()">×</button>
          </header>
          <form [formGroup]="form" (ngSubmit)="save()">
            @if (resource() === 'question-sets') {
              <div class="tabs" role="tablist">
                <button type="button" role="tab" [attr.aria-selected]="activeTab() === 'details'" [class.selected]="activeTab() === 'details'" (click)="activeTab.set('details')">Set details</button>
                <button type="button" role="tab" [attr.aria-selected]="activeTab() === 'preview'" [class.selected]="activeTab() === 'preview'" (click)="showPreview()">Live SurveyJS preview</button>
              </div>
            }
            @if (resource() !== 'question-sets' || activeTab() === 'details') {
              <div class="form-grid">
                @switch (resource()) {
                  @case ('boards') {
                    <label>Board name<input formControlName="name" placeholder="e.g. CBSE" /></label>
                    <label>Code<input formControlName="code" placeholder="e.g. CBSE" /></label>
                    <label class="wide">Description<textarea formControlName="description" rows="3" placeholder="Optional description"></textarea></label>
                    @if (editingId()) { <label>Status<select formControlName="status"><option [ngValue]="EntityStatus.Draft">Draft</option><option [ngValue]="EntityStatus.Published">Published</option><option [ngValue]="EntityStatus.Archived">Archived</option></select></label> }
                  }
                  @case ('classes') {
                    <label>Class name<input formControlName="name" placeholder="Class 1" /></label>
                    <label>Grade number<input type="number" formControlName="grade" min="1" max="12" /></label>
                    @if (editingId()) { <label>Status<select formControlName="status"><option [ngValue]="EntityStatus.Draft">Draft</option><option [ngValue]="EntityStatus.Published">Published</option><option [ngValue]="EntityStatus.Archived">Archived</option></select></label> }
                  }
                  @case ('subjects') {
                    <label>Board<select formControlName="boardId"><option value="">Select a board</option>@for (board of boards(); track board.id) { <option [value]="board.id">{{ board.name }}</option> }</select></label>
                    <label>Class<select formControlName="classLevelId"><option value="">Select a class</option>@for (level of classes(); track level.id) { <option [value]="level.id">{{ level.name }}</option> }</select></label>
                    <label>Subject name<input formControlName="name" placeholder="Mathematics" /></label>
                    <label>Code<input formControlName="code" placeholder="MATH" /></label>
                    <label class="wide">Description<textarea formControlName="description" rows="2"></textarea></label>
                    <label>Display order<input type="number" formControlName="displayOrder" min="0" /></label>
                    @if (editingId()) { <label>Status<select formControlName="status"><option [ngValue]="EntityStatus.Draft">Draft</option><option [ngValue]="EntityStatus.Published">Published</option><option [ngValue]="EntityStatus.Archived">Archived</option></select></label> }
                  }
                  @case ('skill-tags') {
                    <label>Subject<select formControlName="subjectId"><option value="">Select a subject</option>@for (subject of subjects(); track subject.id) { <option [value]="subject.id">{{ subject.name }}</option> }</select></label>
                    <label>Skill name<input formControlName="name" placeholder="Addition within 20" /></label>
                    <label>Code<input formControlName="code" placeholder="ADD-20" /></label>
                    <label class="wide">Description<textarea formControlName="description" rows="2"></textarea></label>
                    @if (editingId()) { <label>Status<select formControlName="status"><option [ngValue]="EntityStatus.Draft">Draft</option><option [ngValue]="EntityStatus.Published">Published</option><option [ngValue]="EntityStatus.Archived">Archived</option></select></label> }
                  }
                  @case ('question-sets') {
                    <label>Subject<select formControlName="subjectId"><option value="">Select a subject</option>@for (subject of subjects(); track subject.id) { <option [value]="subject.id">{{ subject.name }}</option> }</select></label>
                    <label>Set title<input formControlName="title" placeholder="Addition practice" /></label>
                    <label>Set type<select formControlName="type"><option [ngValue]="QuestionSetType.Main">Main</option><option [ngValue]="QuestionSetType.Booster">Booster</option></select></label>
                    <label>Difficulty<select formControlName="difficulty"><option [ngValue]="DifficultyLevel.Easy">Easy</option><option [ngValue]="DifficultyLevel.Medium">Medium</option><option [ngValue]="DifficultyLevel.Hard">Hard</option></select></label>
                    <label>Time limit (minutes)<input type="number" formControlName="timeLimitMinutes" min="1" placeholder="No limit" /></label>
                    <label>Passing threshold (%)<input type="number" formControlName="passingThresholdPercent" min="0" max="100" /></label>
                    <label class="wide checkbox-row"><input type="checkbox" formControlName="allowsFileUpload" /> Allow students to upload answer sheet files (for theoretical / written questions)</label>
                    <label class="wide">Description<textarea formControlName="description" rows="2"></textarea></label>
                    <label class="wide">SurveyJS schema (JSON)<textarea formControlName="surveySchema" rows="6" class="code-input" placeholder='{"elements":[{"type":"radiogroup","name":"q1","title":"Choose an answer","choices":["A","B"]}]}'></textarea><small>Define the question(s) that the live preview will render.</small></label>
                  }
                  @case ('questions') {
                    <label>Question set<select formControlName="questionSetId"><option value="">Select a set</option>@for (set of questionSets(); track set.id) { <option [value]="set.id">{{ set.title }}</option> }</select></label>
                    <label>Skill tag<select formControlName="skillTagId"><option value="">Select a skill</option>@for (tag of skillTags(); track tag.id) { <option [value]="tag.id">{{ tag.name }}</option> }</select></label>
                    <label class="wide">Question type<select formControlName="questionType"><option [ngValue]="QuestionType.MultipleChoice">Multiple choice (auto-graded)</option><option [ngValue]="QuestionType.Theoretical">Theoretical / Written (file upload &amp; teacher review)</option></select></label>
                    <label class="wide">Prompt<input formControlName="promptText" placeholder="What is 4 + 3?" /></label>
                    @if (form.controls.questionType.value === QuestionType.MultipleChoice) {
                      <label class="wide">Answer choices (one per line: value | text)<textarea formControlName="options" rows="4" placeholder="a | 6&#10;b | 7&#10;c | 8"></textarea></label>
                      <label>Correct answer (JSON)<input formControlName="correctAnswer" placeholder='"b"' /></label>
                    } @else {
                      <label class="wide">Model answer / rubric (optional JSON string)<input formControlName="correctAnswer" placeholder="null" /></label>
                    }
                    <label>Difficulty<select formControlName="difficulty"><option [ngValue]="DifficultyLevel.Easy">Easy</option><option [ngValue]="DifficultyLevel.Medium">Medium</option><option [ngValue]="DifficultyLevel.Hard">Hard</option></select></label>
                    <label>Display order<input type="number" formControlName="displayOrder" min="0" /></label>
                    <label>Points<input type="number" formControlName="points" min="1" /></label>
                    <label>Image URL<input formControlName="imageUrl" type="url" /></label>
                    <label>Audio URL<input formControlName="audioUrl" type="url" /></label>
                    <label>Hint<textarea formControlName="hintText" rows="2"></textarea></label>
                    <label>Explanation<textarea formControlName="explanationText" rows="2"></textarea></label>
                    <label class="wide">SurveyJS question override (JSON, optional)<textarea formControlName="surveyQuestion" rows="4" class="code-input" placeholder='{"type":"radiogroup","name":"question","title":"Question prompt","choices":["A","B"]}'></textarea></label>
                    @if (editingId()) { <label>Status<select formControlName="status"><option [ngValue]="EntityStatus.Draft">Draft</option><option [ngValue]="EntityStatus.Published">Published</option><option [ngValue]="EntityStatus.Archived">Archived</option></select></label> }
                  }
                }
                @if (form.invalid && form.touched) { <p class="validation-message wide">Complete all required fields before saving.</p> }
                @if (localError()) { <p class="validation-message wide">{{ localError() }}</p> }
              </div>
            } @else {
              <div class="preview-panel">
                @if (previewError()) { <div class="preview-error">{{ previewError() }}</div> }
                @if (previewModel(); as model) { <survey [model]="model"></survey> }
                @if (!previewModel() && !previewError()) { <div class="preview-empty"><span>◉</span><strong>Preview your question set</strong><small>Add a valid SurveyJS schema in Set details, then return here.</small><button class="button secondary" type="button" (click)="activeTab.set('details')">Edit schema</button></div> }
              </div>
            }
            <footer class="modal-foot">
              <button class="button secondary" type="button" (click)="closeEditor()">Cancel</button>
              @if (resource() === 'question-sets' && activeTab() === 'preview') { <button class="button primary" type="button" (click)="activeTab.set('details')">Back to details</button> }
              @else { <button class="button primary" type="submit" [disabled]="saving()">{{ saving() ? 'Saving…' : editingId() ? 'Save changes' : 'Create ' + singularLabel().toLowerCase() }}</button> }
            </footer>
          </form>
        </section>
      </div>
    }

    @if (bulkOpen()) {
      <div class="modal-backdrop" (click)="closeBulkImport()">
        <section class="editor-modal import-modal" role="dialog" aria-modal="true" aria-labelledby="bulk-title" (click)="$event.stopPropagation()">
          <header class="modal-head"><div><div class="eyebrow">QUESTION AUTHORING</div><h2 id="bulk-title">Bulk import questions</h2></div><button type="button" class="close-button" aria-label="Close import dialog" (click)="closeBulkImport()">×</button></header>
          <div class="import-content">
            <label>Target question set<select [value]="importSetId()" (change)="setImportSet($event)"><option value="">Choose a question set</option>@for (set of questionSets(); track set.id) { <option [value]="set.id">{{ set.title }} · {{ typeLabel(set.type) }}</option> }</select></label>
            <label class="upload-zone"><span class="upload-icon">⇧</span><strong>{{ selectedFile()?.name ?? 'Choose a JSON or CSV file' }}</strong><small>Upload authored questions. Files are sent to the curriculum API.</small><input type="file" accept=".json,.csv,application/json,text/csv" (change)="selectImportFile($event)" /></label>
            <div class="csv-hint"><strong>CSV columns:</strong> PromptText, SkillTagCode, Options, CorrectAnswer, SkillTagName, HintText, ExplanationText, Difficulty, DisplayOrder, Points. Options and CorrectAnswer use JSON values.</div>
            @if (importError()) { <p class="validation-message">{{ importError() }}</p> }
          </div>
          <footer class="modal-foot"><button class="button secondary" type="button" (click)="closeBulkImport()">Cancel</button><button class="button primary" type="button" [disabled]="!selectedFile() || !importSetId() || importing()" (click)="submitImport()">{{ importing() ? 'Importing…' : 'Import questions' }}</button></footer>
        </section>
      </div>
    }

    @if (assignOpen() && assigningSet(); as targetSet) {
      <div class="modal-backdrop" (click)="closeAssignModal()">
        <section class="editor-modal assign-modal" role="dialog" aria-modal="true" aria-labelledby="assign-title" (click)="$event.stopPropagation()">
          <header class="modal-head">
            <div>
              <div class="eyebrow">EXAM ACCESS</div>
              <h2 id="assign-title">Assign students to “{{ targetSet.title }}”</h2>
              <p class="assign-subtitle">Only selected students will see this question set and be able to attempt it.</p>
            </div>
            <button type="button" class="close-button" aria-label="Close assignment dialog" (click)="closeAssignModal()">×</button>
          </header>

          <div class="assign-content">
            <div class="assign-toolbar">
              <input
                type="search"
                class="assign-search"
                [value]="assignSearch()"
                (input)="onAssignSearch($event)"
                placeholder="Search students by name, username, or email…"
                aria-label="Search students"
              />
              <span class="selected-pill">{{ selectedStudentIds().size }} selected</span>
            </div>

            <div class="assign-quick-actions">
              <button type="button" class="text-action" (click)="selectAllVisibleStudents()">Select all visible</button>
              <button type="button" class="text-action clear-link" (click)="clearStudentSelection()">Clear all</button>
              @if (assignMessage()) {
                <span class="assign-feedback">{{ assignMessage() }}</span>
              }
            </div>

            @if (assignLoading()) {
              <div class="assign-empty">Loading students and current assignments…</div>
            } @else if (filteredStudentsForAssign().length === 0) {
              <div class="assign-empty">
                @if (allStudents().length === 0) {
                  No students have been created yet. Add students from the Students page first.
                } @else {
                  No students match your search.
                }
              </div>
            } @else {
              <div class="student-checklist" role="group" aria-label="Students list">
                @for (student of filteredStudentsForAssign(); track student.id) {
                  <label class="student-row" [class.checked]="isStudentSelected(student.id)">
                    <input
                      type="checkbox"
                      [checked]="isStudentSelected(student.id)"
                      (change)="toggleStudentSelection(student.id)"
                    />
                    <span class="student-info">
                      <strong>{{ student.fullName }}</strong>
                      <small>{{ student.username }} · {{ student.email }}</small>
                    </span>
                    <span class="student-meta">
                      @if (student.boardName || student.className) {
                        <span class="code-chip">{{ student.boardName || '—' }} · {{ student.className || '—' }}</span>
                      }
                      @if (!student.isActive) {
                        <span class="inactive-tag">Inactive</span>
                      }
                    </span>
                  </label>
                }
              </div>
            }
            @if (assignError()) {
              <p class="validation-message">{{ assignError() }}</p>
            }
          </div>

          <footer class="modal-foot">
            <button class="button secondary" type="button" (click)="closeAssignModal()">Cancel</button>
            <button class="button primary" type="button" [disabled]="assignSaving() || assignLoading()" (click)="saveAssignments()">
              {{ assignSaving() ? 'Saving…' : 'Save assignments (' + selectedStudentIds().size + ')' }}
            </button>
          </footer>
        </section>
      </div>
    }
  `,
  styles: `
    :host { display:block; }
    .page-heading { display:flex; align-items:flex-end; justify-content:space-between; gap:20px; margin:4px 0 23px; }
    .eyebrow { color:#71839a; font-size:9px; font-weight:800; letter-spacing:1.35px; }
    h1 { margin:8px 0 7px; color:#18324c; font-size:26px; letter-spacing:-.7px; } .page-heading p { margin:0; color:#77879a; font-size:12px; }
    .heading-actions { display:flex; gap:9px; flex-wrap:wrap; }.button { border:0; border-radius:8px; padding:10px 14px; font-size:11px; font-weight:750; }
    .primary { color:white; background:#256b83; box-shadow:0 6px 14px #256b8328; }.primary:disabled { opacity:.55; cursor:wait; }.secondary { color:#315168; border:1px solid #dfe7ed; background:#fff; }
    .summary-strip { display:flex; align-items:center; gap:12px; padding:15px 18px; border:1px solid #e8edf2; border-radius:10px; background:#fff; margin-bottom:16px; }
    .summary-icon { width:35px; height:35px; display:grid; place-items:center; border-radius:9px; background:#e8f4f3; color:#347e78; font-size:18px; }.summary-copy { flex:1; }.summary-copy strong,.summary-copy small { display:block; }.summary-copy strong { color:#2b445c; font-size:12px; }.summary-copy small { color:#8d9bab; font-size:9px; margin-top:4px; }.api-pill,.count-pill { padding:6px 9px; border-radius:20px; background:#eff8f4; color:#49856f; font-size:9px; }.api-pill i { display:inline-block; width:6px; height:6px; background:#50b987; border-radius:50%; margin-right:5px; }
    .table-panel { background:#fff; border:1px solid #e8edf2; border-radius:11px; overflow:hidden; }.table-head { padding:19px 21px; display:flex; justify-content:space-between; align-items:center; }.table-head h2 { margin:0 0 5px; font-size:14px; color:#243e56; }.table-head p { margin:0; color:#8997a6; font-size:10px; }.count-pill { background:#f0f3f6; color:#738497; }
    .table-scroll { overflow-x:auto; } table { width:100%; min-width:650px; border-collapse:collapse; text-align:left; } thead { background:#f8fafc; } th { padding:11px 20px; color:#8c99a7; font-size:8px; letter-spacing:1px; font-weight:800; } td { padding:14px 20px; border-top:1px solid #f0f2f5; color:#627488; font-size:10px; } td strong,td small { display:block; } td strong { color:#334b62; font-size:11px; font-weight:700; } td small { margin-top:4px; color:#9aa6b2; font-size:9px; }.code-chip { display:inline-block; padding:5px 8px; border-radius:5px; background:#f4f6f8; color:#667a8f; font-size:9px; }
    .status { display:inline-block; padding:5px 8px; border-radius:12px; background:#fff5e6; color:#a57527; font-size:8px; font-weight:750; }.status.published { background:#eaf7f0; color:#418466; }.status.archived { background:#f2f2f4; color:#818792; }.actions-heading { text-align:right; }.row-actions { text-align:right; white-space:nowrap; }.icon-action { border:0; background:#f5f7f9; color:#688095; border-radius:6px; width:26px; height:26px; margin-left:5px; }.icon-action.delete { color:#bc665e; }.text-action { border:0; background:transparent; color:#276b83; font-size:9px; font-weight:700; margin-right:7px; }
    .empty-row { text-align:center; padding:43px 15px; }.empty-row > * { display:block; margin:7px auto; }.empty-row strong { font-size:13px; }.empty-row small { font-size:10px; color:#8c9aaa; }.empty-row .button { margin-top:15px; }.empty-icon { font-size:28px; color:#81a2b3; }
    .modal-backdrop { position:fixed; z-index:20; inset:0; padding:24px; background:#0b22375c; display:grid; place-items:center; overflow:auto; }.editor-modal { width:min(760px,100%); max-height:calc(100vh - 48px); overflow:auto; background:#fff; border-radius:13px; box-shadow:0 24px 80px #15354b35; }.modal-head { display:flex; align-items:center; justify-content:space-between; padding:21px 24px 17px; border-bottom:1px solid #edf0f3; }.modal-head h2 { margin:6px 0 0; color:#193650; font-size:18px; }.close-button { border:0; background:#f3f5f7; border-radius:50%; width:30px; height:30px; color:#6d7f91; font-size:20px; }.form-grid { padding:21px 24px; display:grid; grid-template-columns:repeat(2,minmax(0,1fr)); gap:15px; }.form-grid label,.import-content label { display:grid; gap:6px; color:#5f7284; font-size:10px; font-weight:700; }.form-grid label.checkbox-row { display:flex; align-items:center; gap:8px; }.form-grid label.checkbox-row input { width:auto; }.form-grid input,.form-grid select,.form-grid textarea,.import-content select { width:100%; min-width:0; border:1px solid #dfe6ec; border-radius:7px; padding:9px 10px; outline:0; color:#344e65; background:#fff; font-size:11px; }.form-grid input:focus,.form-grid select:focus,.form-grid textarea:focus,.import-content select:focus { border-color:#70a9b5; box-shadow:0 0 0 3px #8ec6c31c; }.form-grid textarea { resize:vertical; }.form-grid label small { color:#91a0ad; font-size:9px; font-weight:400; }.wide { grid-column:1/-1; }.code-input { font:10px/1.5 ui-monospace,SFMono-Regular,Consolas,monospace!important; }.validation-message { grid-column:1/-1; margin:0; color:#b4483f; font-size:10px; }.modal-foot { padding:14px 24px 20px; display:flex; justify-content:flex-end; gap:9px; border-top:1px solid #edf0f3; }
    .tabs { display:flex; gap:18px; padding:0 24px; border-bottom:1px solid #edf0f3; }.tabs button { padding:13px 1px 11px; border:0; border-bottom:2px solid transparent; background:transparent; color:#8795a3; font-size:10px; font-weight:700; }.tabs button.selected { color:#256b83; border-color:#3c9b8a; }
    .preview-panel { padding:20px 24px; min-height:250px; }.preview-error { padding:10px; color:#9e3b32; border-radius:6px; background:#fff1ef; font-size:10px; }.preview-empty { min-height:230px; display:flex; align-items:center; justify-content:center; flex-direction:column; gap:9px; text-align:center; color:#6e8295; }.preview-empty span { font-size:28px; color:#66a493; }.preview-empty strong { color:#324c61; font-size:13px; }.preview-empty small { color:#8a99a7; font-size:10px; }.preview-empty .button { margin-top:5px; }
    .import-modal { width:min(560px,100%); }.import-content { padding:22px 24px; display:grid; gap:18px; }.upload-zone { min-height:145px; border:1px dashed #b6c8d2; border-radius:9px; display:flex!important; align-items:center; justify-content:center; text-align:center; position:relative; background:#f9fbfc; cursor:pointer; }.upload-zone strong { color:#355369; font-size:11px; }.upload-zone small { color:#8999a7; font-size:9px; font-weight:400; }.upload-zone input { position:absolute; inset:0; width:100%; opacity:0; cursor:pointer; }.upload-icon { font-size:23px; color:#4d9a8b; }.csv-hint { padding:10px 12px; background:#f5f8fa; border-radius:7px; color:#748696; font-size:9px; line-height:1.6; }.csv-hint strong { color:#49657b; }
    .assign-action { color:#2f705b; background:#eaf6f0; padding:4px 8px; border-radius:6px; margin-right:8px; }
    .assign-modal { width:min(680px,100%); }
    .assign-subtitle { margin:5px 0 0; color:#7d8e9f; font-size:11px; }
    .assign-content { padding:18px 24px; display:grid; gap:12px; }
    .assign-toolbar { display:flex; align-items:center; gap:10px; flex-wrap:wrap; }
    .assign-search { flex:1; min-width:200px; border:1px solid #dfe6ec; border-radius:8px; padding:9px 12px; font-size:11px; color:#2b445c; outline:0; }
    .assign-search:focus { border-color:#70a9b5; box-shadow:0 0 0 3px #8ec6c31c; }
    .selected-pill { padding:6px 10px; border-radius:999px; background:#e8f4f3; color:#256b83; font-size:10px; font-weight:750; white-space:nowrap; }
    .assign-quick-actions { display:flex; align-items:center; gap:10px; font-size:10px; }
    .clear-link { color:#a14e47; }
    .assign-feedback { margin-left:auto; color:#2d755c; font-weight:600; }
    .student-checklist { max-height:330px; overflow:auto; border:1px solid #e6ecf1; border-radius:10px; display:grid; }
    .student-row { display:flex; align-items:center; gap:12px; padding:11px 14px; border-bottom:1px solid #f0f3f6; cursor:pointer; transition:background .12s; }
    .student-row:last-child { border-bottom:0; }
    .student-row:hover { background:#f8fbfc; }
    .student-row.checked { background:#f1f9f6; }
    .student-row input[type='checkbox'] { width:15px; height:15px; accent-color:#256b83; flex-shrink:0; }
    .student-info { flex:1; min-width:0; }
    .student-info strong, .student-info small { display:block; overflow:hidden; text-overflow:ellipsis; white-space:nowrap; }
    .student-info strong { color:#233e56; font-size:11px; }
    .student-info small { color:#8091a2; font-size:9px; margin-top:2px; }
    .student-meta { display:flex; align-items:center; gap:6px; flex-shrink:0; }
    .inactive-tag { padding:3px 7px; border-radius:999px; background:#f2f2f4; color:#777e89; font-size:8px; font-weight:700; }
    .assign-empty { padding:28px 16px; border:1px dashed #d7e1e9; border-radius:10px; text-align:center; color:#768798; font-size:11px; }
    @media(max-width:640px){.page-heading{align-items:flex-start; flex-direction:column;}.heading-actions{width:100%;}.form-grid{grid-template-columns:1fr;padding:16px;}.wide{grid-column:auto;}.modal-head,.modal-foot{padding-left:16px;padding-right:16px;}.tabs{padding:0 16px;}.modal-backdrop{padding:10px;}.editor-modal{max-height:calc(100vh - 20px);}}
  `,
})
export class CatalogManagerComponent implements OnInit {
  readonly EntityStatus = EntityStatus;
  readonly DifficultyLevel = DifficultyLevel;
  readonly QuestionSetType = QuestionSetType;
  readonly QuestionType = QuestionType;
  readonly route = inject(ActivatedRoute);
  readonly api = inject(AdminApiService);
  private readonly destroyRef = inject(DestroyRef);
  readonly resource = signal<Resource>('boards');
  readonly items = signal<CatalogItem[]>([]);
  readonly boards = signal<BoardDto[]>([]);
  readonly classes = signal<ClassLevelDto[]>([]);
  readonly subjects = signal<SubjectDto[]>([]);
  readonly skillTags = signal<SkillTagDto[]>([]);
  readonly questionSets = signal<QuestionSetDto[]>([]);
  readonly editorOpen = signal(false);
  readonly editingId = signal<string | null>(null);
  readonly activeTab = signal<'details' | 'preview'>('details');
  readonly previewModel = signal<Model | null>(null);
  readonly previewError = signal('');
  readonly localError = signal('');
  readonly saving = signal(false);
  readonly bulkOpen = signal(false);
  readonly selectedFile = signal<File | null>(null);
  readonly importSetId = signal('');
  readonly importError = signal('');
  readonly importing = signal(false);
  readonly assignOpen = signal(false);
  readonly assigningSet = signal<QuestionSetDto | null>(null);
  readonly allStudents = signal<StudentDto[]>([]);
  readonly selectedStudentIds = signal<Set<string>>(new Set());
  readonly assignSearch = signal('');
  readonly assignLoading = signal(false);
  readonly assignSaving = signal(false);
  readonly assignError = signal('');
  readonly assignMessage = signal('');
  readonly filteredStudentsForAssign = computed(() => {
    const q = this.assignSearch().trim().toLowerCase();
    const list = this.allStudents();
    if (!q) return list;
    return list.filter(
      (s) =>
        s.fullName.toLowerCase().includes(q) ||
        s.username.toLowerCase().includes(q) ||
        s.email.toLowerCase().includes(q),
    );
  });
  readonly pageTitle = computed(() => RESOURCE_LABELS[this.resource()].title);
  readonly pageDescription = computed(() => RESOURCE_LABELS[this.resource()].description);

  readonly form = new FormGroup<EditorControls>({
    code: new FormControl('', { nonNullable: true }),
    name: new FormControl('', { nonNullable: true }),
    description: new FormControl('', { nonNullable: true }),
    grade: new FormControl(1, { nonNullable: true }),
    boardId: new FormControl('', { nonNullable: true }),
    classLevelId: new FormControl('', { nonNullable: true }),
    subjectId: new FormControl('', { nonNullable: true }),
    displayOrder: new FormControl(0, { nonNullable: true }),
    title: new FormControl('', { nonNullable: true }),
    difficulty: new FormControl(DifficultyLevel.Easy, { nonNullable: true }),
    type: new FormControl(QuestionSetType.Main, { nonNullable: true }),
    surveySchema: new FormControl('', { nonNullable: true }),
    timeLimitMinutes: new FormControl<number | null>(null),
    passingThresholdPercent: new FormControl(70, { nonNullable: true }),
    allowsFileUpload: new FormControl(false, { nonNullable: true }),
    questionSetId: new FormControl('', { nonNullable: true }),
    skillTagId: new FormControl('', { nonNullable: true }),
    questionType: new FormControl<number>(QuestionType.MultipleChoice, { nonNullable: true }),
    promptText: new FormControl('', { nonNullable: true }),
    imageUrl: new FormControl('', { nonNullable: true }),
    audioUrl: new FormControl('', { nonNullable: true }),
    surveyQuestion: new FormControl('', { nonNullable: true }),
    hintText: new FormControl('', { nonNullable: true }),
    explanationText: new FormControl('', { nonNullable: true }),
    options: new FormControl('', { nonNullable: true }),
    correctAnswer: new FormControl('"a"', { nonNullable: true }),
    points: new FormControl(1, { nonNullable: true }),
    status: new FormControl(EntityStatus.Draft, { nonNullable: true }),
  });

  ngOnInit(): void {
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const candidate = params.get('resource');
      const resource = candidate && VALID_RESOURCES.includes(candidate as Resource) ? (candidate as Resource) : 'boards';
      this.resource.set(resource);
      this.loadItems();
    });
    this.loadReferences();
  }

  singularLabel(): string {
    const singular: Record<Resource, string> = {
      boards: 'Board',
      classes: 'Class',
      subjects: 'Subject',
      'skill-tags': 'Skill tag',
      'question-sets': 'Question set',
      questions: 'Question',
    };
    return singular[this.resource()];
  }

  resourceIcon(): string {
    return ({ boards: '▦', classes: '▤', subjects: '◈', 'skill-tags': '⌗', 'question-sets': '▣', questions: '☷' })[this.resource()];
  }

  editorTitle(): string {
    return `${this.editingId() ? 'Edit' : 'Add'} ${this.singularLabel().toLowerCase()}`;
  }

  isQuestionSet(item: CatalogItem): item is QuestionSetDto {
    return 'questionCount' in item;
  }

  typeLabel(type: QuestionSetType): string {
    return QuestionSetType[type];
  }

  primaryText(item: CatalogItem): string {
    if ('title' in item) return item.title;
    if ('promptText' in item) return item.promptText;
    return item.name;
  }

  secondaryText(item: CatalogItem): string {
    if ('questionCount' in item) return `${item.questionCount} questions · ${item.assignedStudentCount} assigned · ${this.typeLabel(item.type)}${item.allowsFileUpload ? ' · File upload' : ''}`;
    if ('promptText' in item) return `${item.type === QuestionType.Theoretical ? 'Written' : 'MCQ'} · ${item.promptText}`;
    if ('grade' in item) return `Grade ${item.grade}`;
    return item.description ?? 'No description';
  }

  detailText(item: CatalogItem): string {
    if ('code' in item) return item.code;
    if ('promptText' in item) return `Order ${item.displayOrder} · ${item.points} point${item.points === 1 ? '' : 's'}`;
    if ('questionCount' in item) return `${item.passingThresholdPercent}% pass score`;
    return item.id.slice(0, 8).toUpperCase();
  }

  newItem(): void {
    this.editingId.set(null);
    this.localError.set('');
    this.activeTab.set('details');
    this.previewModel.set(null);
    this.previewError.set('');
    this.form.reset({
      code: '',
      name: '',
      description: '',
      grade: 1,
      boardId: '',
      classLevelId: '',
      subjectId: '',
      displayOrder: 0,
      title: '',
      difficulty: DifficultyLevel.Easy,
      type: QuestionSetType.Main,
      surveySchema: '',
      timeLimitMinutes: null,
      passingThresholdPercent: 70,
      allowsFileUpload: false,
      questionSetId: '',
      skillTagId: '',
      questionType: QuestionType.MultipleChoice,
      promptText: '',
      imageUrl: '',
      audioUrl: '',
      surveyQuestion: '',
      hintText: '',
      explanationText: '',
      options: '',
      correctAnswer: '"a"',
      points: 1,
      status: EntityStatus.Draft,
    });
    this.configureValidators();
    this.editorOpen.set(true);
  }

  editItem(item: CatalogItem): void {
    this.newItem();
    this.editingId.set(item.id);
    const resource = this.resource();
    if (resource === 'boards' && 'code' in item) {
      this.form.patchValue({ code: item.code, name: item.name, description: item.description ?? '', status: item.status });
    } else if (resource === 'classes' && 'grade' in item) {
      this.form.patchValue({ name: item.name, grade: item.grade, status: item.status });
    } else if (resource === 'subjects' && 'boardId' in item) {
      this.form.patchValue({
        boardId: item.boardId, classLevelId: item.classLevelId, code: item.code, name: item.name,
        description: item.description ?? '', displayOrder: item.displayOrder, status: item.status,
      });
    } else if (resource === 'skill-tags' && 'subjectId' in item && 'code' in item && !('questionSetId' in item)) {
      this.form.patchValue({ subjectId: item.subjectId, code: item.code, name: item.name, description: item.description ?? '', status: item.status });
    } else if (resource === 'question-sets' && 'questionCount' in item) {
      this.form.patchValue({
        subjectId: item.subjectId, title: item.title, description: item.description ?? '', difficulty: item.difficulty,
        type: item.type, surveySchema: item.surveyJsSchema === null ? '' : JSON.stringify(item.surveyJsSchema, null, 2),
        timeLimitMinutes: item.timeLimitMinutes, passingThresholdPercent: item.passingThresholdPercent, allowsFileUpload: item.allowsFileUpload, status: item.status,
      });
    } else if (resource === 'questions' && 'questionSetId' in item) {
      this.form.patchValue({
        questionSetId: item.questionSetId, skillTagId: item.skillTagId, questionType: item.type, promptText: item.promptText,
        imageUrl: item.imageUrl ?? '', audioUrl: item.audioUrl ?? '',
        surveyQuestion: JSON.stringify(item.surveyJsQuestion, null, 2),
        hintText: item.hintText ?? '', explanationText: item.explanationText ?? '',
        options: item.options.map((option) => `${option.value} | ${option.text}`).join('\n'),
        correctAnswer: JSON.stringify(item.correctAnswer), difficulty: item.difficulty,
        displayOrder: item.displayOrder, points: item.points, status: item.status,
      });
    }
    this.configureValidators();
  }

  closeEditor(): void {
    this.editorOpen.set(false);
    this.localError.set('');
  }

  showPreview(): void {
    this.previewError.set('');
    const schemaText = this.form.controls.surveySchema.value.trim();
    if (!schemaText) {
      this.previewModel.set(null);
      this.previewError.set('Add a SurveyJS schema in Set details to preview the question set.');
      this.activeTab.set('preview');
      return;
    }
    try {
      const schema = JSON.parse(schemaText) as JsonValue;
      if (schema === null || typeof schema !== 'object' || Array.isArray(schema)) {
        throw new Error('SurveyJS schema must be a JSON object.');
      }
      this.previewModel.set(new Model(schema));
    } catch (error) {
      this.previewModel.set(null);
      this.previewError.set(error instanceof Error ? error.message : 'The SurveyJS schema is invalid JSON.');
    }
    this.activeTab.set('preview');
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.localError.set('');
    try {
      const values = this.form.getRawValue();
      const id = this.editingId();
      let request: Observable<unknown>;
      switch (this.resource()) {
        case 'boards': {
          const create: CreateBoardRequest = { code: values.code.trim(), name: values.name.trim(), description: this.nullable(values.description) };
          request = id
            ? this.api.updateBoard(id, { ...create, status: values.status } satisfies UpdateBoardRequest)
            : this.api.createBoard(create);
          break;
        }
        case 'classes': {
          const create: CreateClassLevelRequest = { name: values.name.trim(), grade: values.grade };
          request = id
            ? this.api.updateClass(id, { ...create, status: values.status } satisfies UpdateClassLevelRequest)
            : this.api.createClass(create);
          break;
        }
        case 'subjects': {
          const create: CreateSubjectRequest = {
            boardId: values.boardId, classLevelId: values.classLevelId, code: values.code.trim(),
            name: values.name.trim(), description: this.nullable(values.description), displayOrder: values.displayOrder,
          };
          request = id
            ? this.api.updateSubject(id, { ...create, status: values.status } satisfies UpdateSubjectRequest)
            : this.api.createSubject(create);
          break;
        }
        case 'skill-tags': {
          const create: CreateSkillTagRequest = {
            subjectId: values.subjectId, code: values.code.trim(), name: values.name.trim(), description: this.nullable(values.description),
          };
          request = id
            ? this.api.updateSkillTag(id, { ...create, status: values.status } satisfies UpdateSkillTagRequest)
            : this.api.createSkillTag(create);
          break;
        }
        case 'question-sets': {
          const create: CreateQuestionSetRequest = {
            subjectId: values.subjectId, title: values.title.trim(), description: this.nullable(values.description),
            difficulty: values.difficulty as DifficultyLevel, type: values.type as QuestionSetType,
            surveyJsSchema: values.surveySchema.trim() ? this.parseJson(values.surveySchema, 'SurveyJS schema') : null,
            timeLimitMinutes: values.timeLimitMinutes, passingThresholdPercent: values.passingThresholdPercent,
            allowsFileUpload: values.allowsFileUpload,
          };
          request = id
            ? this.api.updateQuestionSet(id, { ...create, status: values.status } satisfies UpdateQuestionSetRequest)
            : this.api.createQuestionSet(create);
          break;
        }
        case 'questions': {
          const qType = values.questionType as QuestionType;
          const create: CreateQuestionRequest = {
            questionSetId: values.questionSetId, skillTagId: values.skillTagId, promptText: values.promptText.trim(),
            imageUrl: this.nullable(values.imageUrl), audioUrl: this.nullable(values.audioUrl),
            surveyJsQuestion: values.surveyQuestion.trim() ? this.parseJson(values.surveyQuestion, 'SurveyJS question') : null,
            hintText: this.nullable(values.hintText), explanationText: this.nullable(values.explanationText),
            options: qType === QuestionType.Theoretical ? [] : this.parseOptions(values.options),
            correctAnswer: values.correctAnswer.trim() ? this.parseJson(values.correctAnswer, 'Correct answer') : null,
            difficulty: values.difficulty as DifficultyLevel, type: qType, displayOrder: values.displayOrder, points: values.points,
          };
          request = id
            ? this.api.updateQuestion(id, { ...create, status: values.status } satisfies UpdateQuestionRequest)
            : this.api.createQuestion(create);
          break;
        }
      }
      this.saving.set(true);
      request!.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: () => {
          this.saving.set(false);
          this.closeEditor();
          this.loadItems();
          this.loadReferences();
        },
        error: () => this.saving.set(false),
      });
    } catch (error) {
      this.localError.set(error instanceof Error ? error.message : 'The form data could not be prepared.');
    }
  }

  deleteItem(item: CatalogItem): void {
    if (!window.confirm(`Delete “${this.primaryText(item)}”? This action cannot be undone.`)) return;
    let request: Observable<void>;
    switch (this.resource()) {
      case 'boards': request = this.api.deleteBoard(item.id); break;
      case 'classes': request = this.api.deleteClass(item.id); break;
      case 'subjects': request = this.api.deleteSubject(item.id); break;
      case 'skill-tags': request = this.api.deleteSkillTag(item.id); break;
      case 'question-sets': request = this.api.deleteQuestionSet(item.id); break;
      case 'questions': request = this.api.deleteQuestion(item.id); break;
    }
    request!.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.loadItems(); this.loadReferences(); },
      error: () => undefined,
    });
  }

  togglePublished(item: QuestionSetDto): void {
    const request = item.status === EntityStatus.Draft
      ? this.api.publishQuestionSet(item.id)
      : this.api.updateQuestionSet(item.id, {
          subjectId: item.subjectId,
          title: item.title,
          description: item.description,
          difficulty: item.difficulty,
          type: item.type,
          surveyJsSchema: item.surveyJsSchema,
          timeLimitMinutes: item.timeLimitMinutes,
          passingThresholdPercent: item.passingThresholdPercent,
          allowsFileUpload: item.allowsFileUpload,
          status: EntityStatus.Draft,
        });
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.loadItems(); this.loadReferences(); },
      error: () => undefined,
    });
  }

  openBulkImport(): void {
    this.importSetId.set('');
    this.selectedFile.set(null);
    this.importError.set('');
    this.bulkOpen.set(true);
  }

  openAssignModal(set: QuestionSetDto): void {
    this.assigningSet.set(set);
    this.assignSearch.set('');
    this.assignError.set('');
    this.assignMessage.set('');
    this.assignLoading.set(true);
    this.assignOpen.set(true);
    forkJoin({
      students: this.api.getStudents(),
      assignments: this.api.getQuestionSetAssignments(set.id),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ students, assignments }) => {
          this.allStudents.set(students);
          this.selectedStudentIds.set(new Set(assignments.map((a) => a.studentId)));
          this.assignLoading.set(false);
        },
        error: () => {
          this.assignError.set('Could not load students or current assignments.');
          this.assignLoading.set(false);
        },
      });
  }

  closeAssignModal(): void {
    this.assignOpen.set(false);
    this.assigningSet.set(null);
    this.assignError.set('');
    this.assignMessage.set('');
  }

  onAssignSearch(event: Event): void {
    this.assignSearch.set((event.target as HTMLInputElement).value);
  }

  isStudentSelected(studentId: string): boolean {
    return this.selectedStudentIds().has(studentId);
  }

  toggleStudentSelection(studentId: string): void {
    this.selectedStudentIds.update((prev) => {
      const next = new Set(prev);
      if (next.has(studentId)) next.delete(studentId);
      else next.add(studentId);
      return next;
    });
    this.assignMessage.set('');
  }

  selectAllVisibleStudents(): void {
    const visibleIds = this.filteredStudentsForAssign().map((s) => s.id);
    this.selectedStudentIds.update((prev) => {
      const next = new Set(prev);
      for (const id of visibleIds) next.add(id);
      return next;
    });
    this.assignMessage.set('');
  }

  clearStudentSelection(): void {
    this.selectedStudentIds.set(new Set());
    this.assignMessage.set('');
  }

  saveAssignments(): void {
    const set = this.assigningSet();
    if (!set) return;
    this.assignSaving.set(true);
    this.assignError.set('');
    const ids = Array.from(this.selectedStudentIds());
    this.api
      .assignQuestionSetStudents(set.id, ids)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.assignSaving.set(false);
          this.closeAssignModal();
          this.loadItems();
          this.loadReferences();
        },
        error: () => {
          this.assignSaving.set(false);
          this.assignError.set('Could not save student assignments. Please try again.');
        },
      });
  }

  closeBulkImport(): void {
    this.bulkOpen.set(false);
  }

  setImportSet(event: Event): void {
    this.importSetId.set((event.target as HTMLSelectElement).value);
  }

  selectImportFile(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.selectedFile.set(input.files?.[0] ?? null);
    this.importError.set('');
  }

  submitImport(): void {
    const file = this.selectedFile();
    const setId = this.importSetId();
    if (!file || !setId) return;
    this.importing.set(true);
    this.importError.set('');
    file.text().then((content) => {
      const request = file.name.toLowerCase().endsWith('.csv')
        ? this.api.importQuestionsCsv(setId, content)
        : this.api.importQuestions(this.parseBulkJson(content, setId));
      request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: () => {
          this.importing.set(false);
          this.bulkOpen.set(false);
          this.loadItems();
          this.loadReferences();
        },
        error: () => this.importing.set(false),
      });
    }).catch((error: unknown) => {
      this.importing.set(false);
      this.importError.set(error instanceof Error ? error.message : 'The selected file could not be read.');
    });
  }

  private configureValidators(): void {
    for (const control of Object.values(this.form.controls)) {
      control.clearValidators();
      control.updateValueAndValidity({ emitEvent: false });
    }
    const required = (key: keyof EditorControls) => {
      const control = this.form.controls[key];
      control.addValidators(Validators.required);
      control.updateValueAndValidity({ emitEvent: false });
    };
    switch (this.resource()) {
      case 'boards': required('code'); required('name'); break;
      case 'classes': required('name'); required('grade'); break;
      case 'subjects': required('boardId'); required('classLevelId'); required('code'); required('name'); break;
      case 'skill-tags': required('subjectId'); required('code'); required('name'); break;
      case 'question-sets':
        required('subjectId'); required('title'); required('type'); required('difficulty'); required('passingThresholdPercent');
        this.form.controls.passingThresholdPercent.addValidators([Validators.min(0), Validators.max(100)]);
        break;
      case 'questions':
        required('questionSetId'); required('skillTagId'); required('promptText'); required('points');
        this.form.controls.points.addValidators(Validators.min(1));
        break;
    }
    for (const control of Object.values(this.form.controls)) control.updateValueAndValidity({ emitEvent: false });
  }

  private loadItems(): void {
    let request: Observable<CatalogItem[]>;
    switch (this.resource()) {
      case 'boards': request = this.api.getBoards(); break;
      case 'classes': request = this.api.getClasses(); break;
      case 'subjects': request = this.api.getSubjects(); break;
      case 'skill-tags': request = this.api.getSkillTags(); break;
      case 'question-sets': request = this.api.getQuestionSets(); break;
      case 'questions': request = this.api.getQuestions(); break;
    }
    request!.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((items) => this.items.set(items));
  }

  private loadReferences(): void {
    forkJoin({
      boards: this.api.getBoards(),
      classes: this.api.getClasses(),
      subjects: this.api.getSubjects(),
      skillTags: this.api.getSkillTags(),
      questionSets: this.api.getQuestionSets(),
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe((references) => {
      this.boards.set(references.boards);
      this.classes.set(references.classes);
      this.subjects.set(references.subjects);
      this.skillTags.set(references.skillTags);
      this.questionSets.set(references.questionSets);
    });
  }

  private nullable(value: string): string | null {
    const cleaned = value.trim();
    return cleaned || null;
  }

  private parseJson(value: string, label: string): JsonValue {
    try {
      return JSON.parse(value) as JsonValue;
    } catch (error) {
      throw new Error(`${label} must be valid JSON. ${error instanceof Error ? error.message : ''}`);
    }
  }

  private parseOptions(value: string): QuestionOptionDto[] {
    const options = value.split(/\r?\n/).map((line) => line.trim()).filter(Boolean).map((line, index) => {
      const separator = line.indexOf('|');
      const optionValue = separator >= 0 ? line.slice(0, separator).trim() : String.fromCharCode(97 + index);
      const text = separator >= 0 ? line.slice(separator + 1).trim() : line;
      if (!text) throw new Error(`Answer choice on line ${index + 1} has no text.`);
      return { value: optionValue, text };
    });
    if (options.length < 2) throw new Error('Add at least two answer choices.');
    return options;
  }

  private parseBulkJson(contents: string, setId: string): { questionSetId: string; items: BulkImportQuestionItem[] } {
    const parsed: unknown = JSON.parse(contents);
    if (Array.isArray(parsed)) return { questionSetId: setId, items: parsed.map((item) => this.normalizeBulkItem(item)) };
    if (!this.isRecord(parsed)) throw new Error('JSON import must be an array of questions or an object containing items.');
    const rawItems = this.readProperty(parsed, 'items');
    if (!Array.isArray(rawItems)) throw new Error('JSON import must include an items array.');
    const rawSetId = this.readProperty(parsed, 'questionSetId');
    return {
      questionSetId: typeof rawSetId === 'string' && rawSetId ? rawSetId : setId,
      items: rawItems.map((item) => this.normalizeBulkItem(item)),
    };
  }

  private normalizeBulkItem(value: unknown): BulkImportQuestionItem {
    if (!this.isRecord(value)) throw new Error('Every imported question must be a JSON object.');
    const promptText = this.readProperty(value, 'promptText');
    const skillTagCode = this.readProperty(value, 'skillTagCode');
    const rawOptions = this.readProperty(value, 'options');
    const correctAnswer = this.readProperty(value, 'correctAnswer');
    if (typeof promptText !== 'string' || typeof skillTagCode !== 'string' || !Array.isArray(rawOptions) || correctAnswer === undefined) {
      throw new Error('Each question requires promptText, skillTagCode, options, and correctAnswer.');
    }
    const options = rawOptions.map((option): QuestionOptionDto => {
      if (!this.isRecord(option)) throw new Error('Every answer option must be an object with value and text.');
      const optionValue = this.readProperty(option, 'value');
      const text = this.readProperty(option, 'text');
      if (typeof optionValue !== 'string' || typeof text !== 'string') throw new Error('Every answer option needs string value and text.');
      return { value: optionValue, text };
    });
    return {
      promptText,
      skillTagCode,
      skillTagName: this.stringOrNull(this.readProperty(value, 'skillTagName')),
      options,
      correctAnswer: this.requireJsonValue(correctAnswer, 'Correct answer'),
      hintText: this.stringOrNull(this.readProperty(value, 'hintText')),
      explanationText: this.stringOrNull(this.readProperty(value, 'explanationText')),
      imageUrl: this.stringOrNull(this.readProperty(value, 'imageUrl')),
      audioUrl: this.stringOrNull(this.readProperty(value, 'audioUrl')),
      difficulty: this.numberOrEnum(this.readProperty(value, 'difficulty'), DifficultyLevel.Easy),
      displayOrder: this.numberOrDefault(this.readProperty(value, 'displayOrder'), 0),
      points: this.numberOrDefault(this.readProperty(value, 'points'), 1),
    };
  }

  private readProperty(record: Record<string, unknown>, name: string): unknown {
    const key = Object.keys(record).find((candidate) => candidate.toLowerCase() === name.toLowerCase());
    return key ? record[key] : undefined;
  }

  private isRecord(value: unknown): value is Record<string, unknown> {
    return typeof value === 'object' && value !== null && !Array.isArray(value);
  }

  private requireJsonValue(value: unknown, label: string): JsonValue {
    if (value === null || typeof value === 'string' || typeof value === 'number' || typeof value === 'boolean') return value;
    if (Array.isArray(value)) return value.map((item) => this.requireJsonValue(item, label));
    if (this.isRecord(value)) {
      return Object.fromEntries(Object.entries(value).map(([key, item]) => [key, this.requireJsonValue(item, label)]));
    }
    throw new Error(`${label} must contain JSON data.`);
  }

  private stringOrNull(value: unknown): string | null {
    return typeof value === 'string' && value.trim() ? value.trim() : null;
  }

  private numberOrDefault(value: unknown, fallback: number): number {
    return typeof value === 'number' && Number.isFinite(value) ? value : fallback;
  }

  private numberOrEnum(value: unknown, fallback: DifficultyLevel): DifficultyLevel {
    if (typeof value === 'number' && [0, 1, 2].includes(value)) return value as DifficultyLevel;
    if (typeof value === 'string' && value in DifficultyLevel) {
      const candidate = DifficultyLevel[value as keyof typeof DifficultyLevel];
      if (typeof candidate === 'number') return candidate;
    }
    return fallback;
  }
}
