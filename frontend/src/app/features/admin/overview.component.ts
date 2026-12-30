import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { AdminApiService } from '../../core/services/admin-api.service';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink],
  selector: 'app-admin-overview',
  template: `
    <div class="welcome">
      <div>
        <div class="eyebrow">ADMINISTRATION / HOME</div>
        <h1>Curriculum overview</h1>
        <p>Configure learning content and guide each student’s next step.</p>
      </div>
      <a class="button primary" routerLink="/admin/catalog/question-sets">+ Create question set</a>
    </div>
    <div class="stats-grid">
      <article class="stat-card"><span class="stat-icon mint">▦</span><div><span class="stat-name">Boards</span><strong>{{ counts().boards }}</strong><small>Curriculum frameworks</small></div></article>
      <article class="stat-card"><span class="stat-icon blue">▣</span><div><span class="stat-name">Question sets</span><strong>{{ counts().sets }}</strong><small>Practice and booster sets</small></div></article>
      <article class="stat-card"><span class="stat-icon purple">☷</span><div><span class="stat-name">Questions</span><strong>{{ counts().questions }}</strong><small>Across all question sets</small></div></article>
      <article class="stat-card"><span class="stat-icon amber">⤳</span><div><span class="stat-name">Workflows</span><strong>{{ counts().workflows }}</strong><small>Adaptive learning paths</small></div></article>
    </div>
    <div class="content-grid">
      <section class="panel">
        <div class="panel-head"><div><h2>Curriculum setup</h2><p>Build your curriculum from the foundation up.</p></div><span class="pill">{{ counts().subjects }} subjects</span></div>
        <div class="setup-list">
          @for (step of setupSteps; track step.title; let index = $index) {
            <a class="setup-row" [routerLink]="step.link"><span class="step-number">{{ index + 1 }}</span><span class="step-copy"><strong>{{ step.title }}</strong><small>{{ step.detail }}</small></span><span class="step-count">{{ step.count() }}</span><span class="arrow">›</span></a>
          }
        </div>
      </section>
      <section class="panel workflow-card">
        <span class="feature-icon">⤳</span>
        <div class="eyebrow">ADAPTIVE LEARNING</div>
        <h2>Build a smarter learning path</h2>
        <p>Connect Main and Booster question sets with score and skill mastery rules.</p>
        <a class="button dark" routerLink="/admin/workflows">Open workflow builder <span>→</span></a>
      </section>
    </div>
  `,
  styles: `
    .welcome { display:flex; align-items:flex-end; justify-content:space-between; gap:20px; margin: 4px 0 26px; }
    .eyebrow { color:#71839a; font-size:9px; font-weight:800; letter-spacing:1.35px; }
    h1 { margin:8px 0 7px; color:#18324c; font-size:26px; letter-spacing:-.7px; } p { margin:0; color:#77879a; font-size:12px; }
    .button { border:0; border-radius:8px; padding:11px 15px; font-size:11px; font-weight:750; display:inline-flex; gap:14px; align-items:center; }
    .primary { color:white; background:#256b83; box-shadow:0 6px 14px #256b8328; }.dark { color:white; background:#163b58; margin-top:20px; }
    .stats-grid { display:grid; grid-template-columns:repeat(4,minmax(0,1fr)); gap:15px; margin-bottom:18px; }
    .stat-card { display:flex; align-items:flex-start; gap:14px; padding:18px; border:1px solid #e9edf3; border-radius:11px; background:#fff; box-shadow:0 4px 12px #20395405; }
    .stat-icon { width:37px; height:37px; display:grid; place-items:center; border-radius:10px; font-size:17px; }
    .mint { background:#e5f7f0; color:#278366; }.blue { background:#e8f1fb; color:#4276a9; }.purple { background:#f0edfc; color:#7665b5; }.amber { background:#fff4e2; color:#c28a2d; }
    .stat-name { display:block; font-size:11px; color:#7f8ea0; }.stat-card strong { display:block; font-size:25px; margin:4px 0 3px; color:#1e3952; }.stat-card small { color:#96a2b1; font-size:9px; }
    .content-grid { display:grid; grid-template-columns:1.4fr 1fr; gap:18px; }
    .panel { background:#fff; border:1px solid #e9edf3; border-radius:11px; padding:21px; }
    .panel-head { display:flex; align-items:center; justify-content:space-between; margin-bottom:13px; }.panel h2 { margin:0 0 6px; font-size:15px; color:#213c56; }.panel-head p { font-size:10px; }.pill { background:#eef4f7; color:#587486; padding:6px 9px; border-radius:15px; font-size:9px; }
    .setup-row { display:flex; align-items:center; gap:12px; padding:12px 0; border-top:1px solid #f0f2f6; }.step-number { width:24px; height:24px; display:grid; place-items:center; border-radius:50%; background:#eef4f7; color:#547186; font-size:10px; font-weight:800; }.step-copy { flex:1; }.step-copy strong,.step-copy small { display:block; }.step-copy strong { font-size:11px; color:#30495f; }.step-copy small { margin-top:4px; color:#98a4b1; font-size:9px; }.step-count { font-size:10px; color:#8293a4; }.arrow { color:#9aa8b6; }
    .workflow-card { background:linear-gradient(140deg,#eaf7f3,#edf3fb); position:relative; overflow:hidden; padding:25px; }.feature-icon { display:grid; place-items:center; width:42px; height:42px; background:#fff; color:#2b7c73; border-radius:12px; font-size:22px; margin-bottom:21px; }.workflow-card h2 { max-width:220px; font-size:19px; line-height:1.35; margin:10px 0; }.workflow-card p { max-width:280px; line-height:1.7; font-size:11px; }
    @media(max-width:1000px){.stats-grid{grid-template-columns:repeat(2,minmax(0,1fr));}.content-grid{grid-template-columns:1fr;}}
    @media(max-width:560px){.welcome{align-items:flex-start; flex-direction:column;}.stats-grid{grid-template-columns:1fr;}}
  `,
})
export class OverviewComponent {
  private readonly api = inject(AdminApiService);
  readonly counts = signal({ boards: 0, classes: 0, subjects: 0, tags: 0, sets: 0, questions: 0, workflows: 0 });

  readonly setupSteps = [
    { title: 'Boards', detail: 'ICSE, CBSE and other frameworks', link: '/admin/catalog/boards', count: () => this.counts().boards },
    { title: 'Classes', detail: 'Set grade levels for each board', link: '/admin/catalog/classes', count: () => this.counts().classes },
    { title: 'Subjects', detail: 'Organize learning by subject', link: '/admin/catalog/subjects', count: () => this.counts().subjects },
    { title: 'Skill tags', detail: 'Define measurable learning skills', link: '/admin/catalog/skill-tags', count: () => this.counts().tags },
  ];

  constructor() {
    forkJoin({
      boards: this.api.getBoards(),
      classes: this.api.getClasses(),
      subjects: this.api.getSubjects(),
      tags: this.api.getSkillTags(),
      sets: this.api.getQuestionSets(),
      questions: this.api.getQuestions(),
      workflows: this.api.getWorkflows(),
    }).subscribe((data) => {
      this.counts.set({
        boards: data.boards.length,
        classes: data.classes.length,
        subjects: data.subjects.length,
        tags: data.tags.length,
        sets: data.sets.length,
        questions: data.questions.length,
        workflows: data.workflows.length,
      });
    });
  }
}
