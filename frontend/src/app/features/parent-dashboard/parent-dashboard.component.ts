import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { StudentAnalyticsSummaryDto } from '../../core/models/application-dtos';
import { StudentApiService } from '../../core/services/student-api.service';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DatePipe, ReactiveFormsModule],
  selector: 'app-parent-dashboard',
  template: `
    <main class="dashboard">
      <header><a class="brand" href="/admin">TotsToTops</a><span>Parent &amp; teacher view</span></header>
      <section class="intro"><div class="eyebrow">LEARNING PROGRESS</div><h1>Student mastery dashboard</h1><p>Enter the student ID to view progress recorded by the learning portal.</p></section>
      <form class="lookup" (ngSubmit)="loadSummary()"><label>Student ID<input [formControl]="studentId" placeholder="Student GUID" /></label><button type="submit" [disabled]="studentId.invalid || loading()">{{ loading() ? 'Loading…' : 'View progress' }}</button></form>
      @if (summary(); as data) {
        <section class="summary-grid"><article><small>Overall accuracy</small><strong>{{ data.overallAccuracyPercent }}%</strong></article><article><small>Practice attempts</small><strong>{{ data.attemptCount }}</strong></article><article><small>Skills tracked</small><strong>{{ data.masteryMatrix.length }}</strong></article></section>
        <section class="panel"><div class="panel-title"><h2>Skill mastery</h2><small>Generated {{ data.generatedAt | date:'mediumDate' }}</small></div>
          @for (skill of data.masteryMatrix; track skill.skillTagId) {
            <div class="skill-row"><div class="skill-copy"><strong>{{ skill.skillTagName }}</strong><small>{{ skill.subjectName }} · {{ skill.correctCount }}/{{ skill.questionCount }} correct</small></div><div class="progress"><span [style.width.%]="skill.accuracyPercent"></span></div><strong class="percent">{{ skill.accuracyPercent }}%</strong></div>
          } @empty { <p class="empty">No skill activity has been recorded yet.</p> }
        </section>
        @if (data.weakAreas.length) { <section class="panel"><h2>Skills to practice next</h2><div class="weak-list">@for (skill of data.weakAreas; track skill.skillTagId) { <span>{{ skill.skillTagName }} <b>{{ skill.accuracyPercent }}%</b></span> }</div></section> }
      } @else if (error()) { <div class="error" role="alert">{{ error() }}</div> }
      @else { <div class="hint">Progress and printable worksheet details appear here after a student ID is entered.</div> }
    </main>
  `,
  styles: `
    :host{display:block;min-height:100vh;background:#f5f8fb}.dashboard{max-width:940px;margin:auto;padding:24px}.dashboard header{display:flex;align-items:center;gap:15px;padding-bottom:19px;border-bottom:1px solid #e4eaf0;color:#8291a1;font-size:11px}.brand{font-weight:800;color:#23455b}.intro{padding:42px 0 20px}.eyebrow{color:#628f9a;font-size:9px;font-weight:800;letter-spacing:1.4px}.intro h1{margin:8px 0;color:#1c3a55;font-size:26px}.intro p{margin:0;color:#7d8d9c;font-size:11px}.lookup{padding:15px;background:#fff;border:1px solid #e7edf2;border-radius:10px;display:flex;align-items:flex-end;gap:10px}.lookup label{flex:1;color:#718395;font-size:9px;font-weight:700}.lookup input{display:block;width:100%;margin-top:6px;border:1px solid #dfe6ec;border-radius:7px;padding:10px;font-size:11px;color:#3a5368}.lookup button{border:0;border-radius:7px;padding:11px 15px;background:#286e82;color:white;font-size:10px;font-weight:700}.lookup button:disabled{opacity:.55}.summary-grid{display:grid;grid-template-columns:repeat(3,1fr);gap:12px;margin:16px 0}.summary-grid article,.panel{background:#fff;border:1px solid #e7edf2;border-radius:10px;padding:17px}.summary-grid small,.summary-grid strong{display:block}.summary-grid small{color:#8695a3;font-size:9px}.summary-grid strong{margin-top:7px;color:#24465c;font-size:24px}.panel{margin-top:13px}.panel h2{margin:0;color:#2b475d;font-size:13px}.panel-title{display:flex;justify-content:space-between;align-items:center;margin-bottom:12px}.panel-title small{color:#91a0ad;font-size:9px}.skill-row{display:flex;align-items:center;gap:15px;padding:12px 0;border-top:1px solid #f0f3f5}.skill-copy{width:180px}.skill-copy strong,.skill-copy small{display:block}.skill-copy strong{color:#3a5368;font-size:10px}.skill-copy small{margin-top:4px;color:#94a1ad;font-size:8px}.progress{height:7px;background:#edf2f4;border-radius:8px;flex:1;overflow:hidden}.progress span{display:block;height:100%;border-radius:8px;background:#69b497}.percent{width:38px;text-align:right;color:#557a6d;font-size:9px}.weak-list{display:flex;flex-wrap:wrap;gap:8px;margin-top:12px}.weak-list span{padding:8px 10px;background:#fff6e8;border-radius:8px;color:#866d43;font-size:9px}.weak-list b{margin-left:7px}.hint,.empty{padding:22px;border-radius:9px;color:#8495a4;background:#fff;font-size:10px;margin-top:14px}.error{margin-top:14px;padding:13px;background:#fff0ee;border-radius:8px;color:#a64037;font-size:10px}@media(max-width:600px){.lookup{align-items:stretch;flex-direction:column}.summary-grid{grid-template-columns:1fr}.skill-copy{width:125px}}
  `,
})
export class ParentDashboardComponent {
  private readonly api = inject(StudentApiService);
  readonly studentId = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.pattern(/^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i)] });
  readonly summary = signal<StudentAnalyticsSummaryDto | null>(null);
  readonly error = signal('');
  readonly loading = signal(false);

  loadSummary(): void {
    if (this.studentId.invalid) {
      this.studentId.markAsTouched();
      this.error.set('Enter a valid student GUID.');
      return;
    }
    this.error.set('');
    this.loading.set(true);
    this.api.getAnalytics(this.studentId.value).subscribe({
      next: (summary) => { this.summary.set(summary); this.loading.set(false); },
      error: () => { this.summary.set(null); this.loading.set(false); this.error.set('Student progress could not be loaded. Check the ID and try again.'); },
    });
  }
}
