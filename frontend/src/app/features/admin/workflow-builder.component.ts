import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, OnInit, ViewChild, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Vflow, Connection, Edge, StaticEdge, StaticNode, createEdge, createEdges, createNodes, toStaticEdges, toStaticNodes } from 'ngx-vflow';
import { Observable, forkJoin } from 'rxjs';
import {
  BoardDto,
  ClassLevelDto,
  CreateWorkflowRequest,
  EntityStatus,
  JsonValue,
  QuestionSetDto,
  QuestionSetType,
  SubjectDto,
  UpdateWorkflowRequest,
  WorkflowGraphDto,
} from '../../core/models/application-dtos';
import { AdminApiService } from '../../core/services/admin-api.service';
import { GsapFeedbackService } from '../../shared/services/gsap-feedback.service';

type BranchRule = 'passScore' | 'weakSkillCount';
type FlowNodeKind = 'start' | 'questionSet' | 'decision' | 'end';
interface FlowNodeData {
  kind: FlowNodeKind;
  label: string;
  questionSetId?: string;
  questionSetType?: 'Main' | 'Booster';
  type?: QuestionSetType;
  thresholdPercent?: number;
}
interface FlowEdgeData {
  rule: BranchRule;
  threshold: number;
  condition: string;
  label: string;
}
interface WorkflowControls {
  title: FormControl<string>;
  description: FormControl<string>;
  boardId: FormControl<string>;
  classLevelId: FormControl<string>;
  subjectId: FormControl<string>;
  thresholdPercent: FormControl<number>;
}

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, Vflow],
  selector: 'app-workflow-builder',
  template: `
    <div class="page-heading">
      <div>
        <div class="eyebrow">ADAPTIVE LEARNING / WORKFLOWS</div>
        <h1>Learning workflow builder</h1>
        <p>Connect question sets and route students using performance signals.</p>
      </div>
      <div class="heading-actions">
        <select class="workflow-select" aria-label="Load saved workflow" [value]="activeWorkflowId()" (change)="selectWorkflow($event)">
          <option value="">New workflow</option>
          @for (workflow of workflows(); track workflow.id) { <option [value]="workflow.id">{{ workflow.title }} · v{{ workflow.version }}</option> }
        </select>
        <button class="button secondary" type="button" (click)="newWorkflow()">New</button>
        <button class="button primary" type="button" [disabled]="saving()" (click)="saveWorkflow()">{{ saving() ? 'Saving…' : 'Save workflow' }}</button>
        @if (activeWorkflowId() && activeStatus() === EntityStatus.Draft) {
          <button class="button publish" type="button" [disabled]="saving()" (click)="publishWorkflow()">Publish</button>
        }
      </div>
    </div>
    @if (workflowMessage()) { <div class="workflow-message" role="status">{{ workflowMessage() }}</div> }

    <form class="workflow-meta" [formGroup]="form">
      <label>Workflow title<input formControlName="title" placeholder="Class 1 addition pathway" /></label>
      <label>Description<input formControlName="description" placeholder="Optional description" /></label>
      <label>Board<select formControlName="boardId" (change)="filterSubjects()"><option value="">Select</option>@for (board of boards(); track board.id) { <option [value]="board.id">{{ board.name }}</option> }</select></label>
      <label>Class<select formControlName="classLevelId" (change)="filterSubjects()"><option value="">Select</option>@for (level of classes(); track level.id) { <option [value]="level.id">{{ level.name }}</option> }</select></label>
      <label>Subject<select formControlName="subjectId" (change)="loadWorkflows()"><option value="">Select</option>@for (subject of visibleSubjects(); track subject.id) { <option [value]="subject.id">{{ subject.name }}</option> }</select></label>
      <label>Pass threshold (%)<input type="number" formControlName="thresholdPercent" min="0" max="100" (change)="updateThreshold()" /></label>
    </form>

    <div class="builder-layout">
      <aside class="palette">
        <div class="palette-heading"><span class="palette-icon">＋</span><div><strong>Question set nodes</strong><small>Choose a set, then add it to the canvas.</small></div></div>
        <label class="set-picker">Available question set<select [value]="selectedSetId()" (change)="setSelectedSet($event)"><option value="">Select a question set</option>@for (set of availableSets(); track set.id) { <option [value]="set.id">{{ set.title }} · {{ typeName(set.type) }}</option> }</select></label>
        <div class="add-node-buttons">
          <button type="button" (click)="addNode(QuestionSetType.Main)"><span class="node-dot main"></span>Add Main node</button>
          <button type="button" (click)="addNode(QuestionSetType.Booster)"><span class="node-dot booster"></span>Add Booster node</button>
        </div>
        <div class="rule-guide">
          <div class="eyebrow">BRANCH RULES</div>
          <p>Connect the right handle of one set to the left handle of another, then choose the condition.</p>
          <span><b>Pass score</b> routes on score ≥ 80%</span>
          <span><b>Weak skills</b> routes on weakSkillCount ≥ 2</span>
        </div>
        <div class="canvas-tip"><span>↖</span> Drag nodes to arrange your pathway. Drag between handles to connect them.</div>
      </aside>

      <section class="canvas-panel">
        <div class="canvas-heading"><div><strong>Workflow canvas</strong><small>{{ nodes().length }} nodes · {{ edges().length }} connections</small></div><span class="saved-state" [class.draft]="activeStatus() === EntityStatus.Draft">{{ statusName(activeStatus()) }}</span></div>
        <div #flowShell class="flow-shell">
          <vflow class="flow-canvas" [nodes]="nodes()" [edges]="edges()" (connect)="connectNodes($event)">
            <ng-template vNode let-node>
              <article class="flow-node" [class.booster-node]="node.data().questionSetType === 'Booster'" [class.decision-node]="node.data().kind === 'decision'" [class.control-node]="node.data().kind === 'start' || node.data().kind === 'end'">
                <span class="flow-handle" vHandle handleType="target" position="left"></span>
                <div class="node-type">{{ nodeTypeLabel(node.data()) }}</div>
                <strong>{{ node.data().label }}</strong>
                <small>{{ node.data().questionSetId?.slice(0, 8) ?? (node.data().thresholdPercent !== undefined ? 'Threshold ' + node.data().thresholdPercent + '%' : 'Workflow node') }}</small>
                <span class="flow-handle" vHandle handleType="source" position="right"></span>
              </article>
            </ng-template>
            <ng-template vEdge let-edge>
              <svg:g>
                <svg:path class="flow-edge" [attr.d]="edge.path()" fill="none" stroke="#77a89e" stroke-width="2" />
              </svg:g>
            </ng-template>
          </vflow>
          @if (!nodes().length) {
            <div class="canvas-empty"><span>⌘</span><strong>Your learning path starts here</strong><small>Add a Main question set node, then connect a Booster node for remediation.</small></div>
          }
        </div>
        <div class="connections">
          <div class="connections-head"><div><strong>Branch conditions</strong><small>Configure a rule for each connection.</small></div></div>
          @for (edge of edges(); track edge.id) {
            <div class="connection-row">
              <span class="connection-line"></span>
              <span class="connection-title">{{ endpointLabel(edge.source) }} <b>→</b> {{ endpointLabel(edge.target) }}</span>
              <select [value]="edge.data()?.rule ?? 'passScore'" (change)="updateEdgeRule(edge, $event)" aria-label="Branch condition">
                <option value="passScore">passScore ≥ 80%</option>
                <option value="weakSkillCount">weakSkillCount ≥ 2</option>
              </select>
              <button type="button" class="remove-edge" aria-label="Remove connection" (click)="removeEdge(edge.id)">×</button>
            </div>
          } @empty {
            <div class="no-connections">No branch conditions yet. Connect two nodes on the canvas to add one.</div>
          }
        </div>
      </section>
    </div>
  `,
  styles: `
    :host { display:block; }.page-heading { display:flex; align-items:flex-end; justify-content:space-between; gap:18px; margin:4px 0 20px; }.eyebrow { color:#71839a; font-size:9px; font-weight:800; letter-spacing:1.35px; }h1 { margin:8px 0 7px; color:#18324c; font-size:25px; letter-spacing:-.7px; }.page-heading p { margin:0; color:#77879a; font-size:11px; }.heading-actions { display:flex; flex-wrap:wrap; gap:8px; align-items:center; }.workflow-message { margin:-8px 0 14px; padding:10px 12px; border-radius:7px; background:#fff6e8; color:#8b6a36; font-size:10px; }
    .button { border:0; border-radius:8px; padding:10px 13px; font-size:10px; font-weight:750; }.primary { background:#256b83; color:white; }.secondary { background:#fff; color:#315168; border:1px solid #dfe7ed; }.publish { background:#e9f6ef; color:#3e8164; }.button:disabled { opacity:.55; }.workflow-select,.workflow-meta select,.workflow-meta input,.set-picker select,.connection-row select { border:1px solid #dfe6ec; border-radius:7px; padding:9px 10px; background:#fff; color:#415b70; font-size:10px; outline:0; }
    .workflow-meta { display:grid; grid-template-columns:1.3fr 1.4fr 1fr 1fr 1.1fr .8fr; gap:10px; padding:14px; border:1px solid #e8edf2; border-radius:10px; background:#fff; margin-bottom:15px; }.workflow-meta label,.set-picker { display:grid; gap:5px; color:#708193; font-size:9px; font-weight:700; }.workflow-meta input,.workflow-meta select { min-width:0; }
    .builder-layout { display:grid; grid-template-columns:240px minmax(0,1fr); gap:14px; align-items:stretch; }.palette,.canvas-panel { border:1px solid #e8edf2; border-radius:10px; background:#fff; }.palette { padding:16px; display:flex; flex-direction:column; }.palette-heading { display:flex; gap:10px; align-items:center; margin-bottom:18px; }.palette-heading strong,.palette-heading small,.canvas-heading strong,.canvas-heading small { display:block; }.palette-heading strong,.canvas-heading strong { color:#2e485f; font-size:11px; }.palette-heading small,.canvas-heading small { color:#8c9aaa; font-size:9px; margin-top:4px; }.palette-icon { width:27px; height:27px; display:grid; place-items:center; border-radius:8px; background:#e9f5f1; color:#398a72; font-size:18px; }.set-picker select { width:100%; margin-top:2px; }.add-node-buttons { display:grid; gap:7px; margin-top:13px; }.add-node-buttons button { padding:10px; text-align:left; border:1px solid #e6ebef; border-radius:7px; background:#fff; color:#566d80; font-size:9px; font-weight:700; }.add-node-buttons button:hover { border-color:#81b7aa; background:#f6fbf9; }.node-dot { display:inline-block; width:8px; height:8px; border-radius:50%; margin-right:7px; background:#5fa48d; }.node-dot.booster { background:#8b7cb8; }
    .rule-guide { margin-top:23px; padding-top:14px; border-top:1px solid #edf0f3; }.rule-guide p { color:#8796a5; font-size:9px; line-height:1.55; }.rule-guide span { display:block; margin-top:9px; color:#778a9a; font-size:9px; }.rule-guide b { color:#526d7f; }.canvas-tip { margin-top:auto; padding:12px 9px 2px; color:#8a9aa7; font-size:8px; line-height:1.5; }.canvas-tip span { color:#5f9a87; font-size:12px; margin-right:4px; }
    .canvas-panel { min-width:0; overflow:hidden; }.canvas-heading { height:54px; padding:0 16px; display:flex; justify-content:space-between; align-items:center; border-bottom:1px solid #edf0f3; }.saved-state { font-size:8px; font-weight:750; color:#43836a; background:#eaf6ef; border-radius:12px; padding:5px 8px; }.saved-state.draft { color:#98702d; background:#fff5e3; }.flow-shell { position:relative; height:380px; background-color:#fbfcfd; background-image:radial-gradient(#d5dfe6 .8px,transparent .8px); background-size:17px 17px; }.flow-canvas { display:block; width:100%; height:100%; }.flow-node { width:184px; position:relative; border:1px solid #cfe5dc; border-left:4px solid #5ca58a; border-radius:9px; padding:13px 15px; background:#fff; box-shadow:0 5px 14px #21433b15; }.flow-node.booster-node { border-color:#e1dbf1; border-left-color:#8b7cb8; }.flow-node .node-type { color:#538a74; font-size:7px; font-weight:800; letter-spacing:1px; margin-bottom:6px; }.flow-node.booster-node .node-type { color:#8172ad; }.flow-node strong { display:block; overflow:hidden; text-overflow:ellipsis; white-space:nowrap; color:#304c61; font-size:11px; }.flow-node small { display:block; margin-top:6px; color:#95a2ae; font-size:8px; }.flow-handle { position:absolute; width:11px; height:11px; border:2px solid #fff; border-radius:50%; background:#63a58f; box-shadow:0 0 0 1px #63a58f; }.booster-node .flow-handle { background:#8b7cb8; box-shadow:0 0 0 1px #8b7cb8; }.flow-edge { stroke:#69a591; }.canvas-empty { pointer-events:none; position:absolute; inset:0; display:flex; flex-direction:column; align-items:center; justify-content:center; text-align:center; color:#8b9aaa; }.canvas-empty span { font-size:28px; color:#88b9a9; }.canvas-empty strong { margin-top:8px; color:#4e6679; font-size:11px; }.canvas-empty small { margin-top:6px; max-width:280px; font-size:9px; line-height:1.5; }
    .connections { border-top:1px solid #edf0f3; }.connections-head { padding:14px 16px 8px; }.connections-head strong,.connections-head small { display:block; }.connections-head strong { color:#2e485f; font-size:10px; }.connections-head small { margin-top:4px; color:#8c9aaa; font-size:8px; }.connection-row { display:flex; align-items:center; gap:10px; padding:9px 16px; border-top:1px solid #f1f3f5; }.connection-line { height:2px; width:20px; background:#76aa9d; }.connection-title { flex:1; color:#63798a; font-size:9px; overflow:hidden; text-overflow:ellipsis; white-space:nowrap; }.connection-title b { margin:0 4px; color:#8aa195; }.connection-row select { padding:7px 8px; font-size:9px; }.remove-edge { border:0; border-radius:5px; width:24px; height:24px; color:#b26057; background:#fff2f0; font-size:16px; }.no-connections { padding:12px 16px 16px; color:#91a0ad; font-size:9px; }
    @media(max-width:1100px){.workflow-meta{grid-template-columns:repeat(3,minmax(0,1fr));}}@media(max-width:800px){.page-heading{align-items:flex-start; flex-direction:column;}.builder-layout{grid-template-columns:1fr;}.workflow-meta{grid-template-columns:repeat(2,minmax(0,1fr));}.palette{order:1}.canvas-panel{order:0}.flow-shell{height:320px;}}@media(max-width:500px){.workflow-meta{grid-template-columns:1fr;}.connection-row{flex-wrap:wrap;}.connection-row select{margin-left:30px;}}
  `,
})
export class WorkflowBuilderComponent implements OnInit {
  readonly EntityStatus = EntityStatus;
  readonly QuestionSetType = QuestionSetType;
  private readonly api = inject(AdminApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly feedback = inject(GsapFeedbackService);

  readonly boards = signal<BoardDto[]>([]);
  readonly classes = signal<ClassLevelDto[]>([]);
  readonly subjects = signal<SubjectDto[]>([]);
  readonly visibleSubjects = signal<SubjectDto[]>([]);
  readonly questionSets = signal<QuestionSetDto[]>([]);
  readonly availableSets = signal<QuestionSetDto[]>([]);
  readonly workflows = signal<WorkflowGraphDto[]>([]);
  readonly nodes = signal(createNodes<FlowNodeData>([]));
  readonly edges = signal(createEdges<FlowEdgeData>([]));
  readonly selectedSetId = signal('');
  readonly activeWorkflowId = signal<string | null>(null);
  readonly activeStatus = signal<EntityStatus>(EntityStatus.Draft);
  readonly saving = signal(false);
  readonly workflowMessage = signal('');
  @ViewChild('flowShell') private flowShell?: ElementRef<HTMLElement>;

  readonly form = new FormGroup<WorkflowControls>({
    title: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    description: new FormControl('', { nonNullable: true }),
    boardId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    classLevelId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    subjectId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    thresholdPercent: new FormControl(80, { nonNullable: true, validators: [Validators.min(0), Validators.max(100)] }),
  });

  ngOnInit(): void {
    forkJoin({
      boards: this.api.getBoards(),
      classes: this.api.getClasses(),
      subjects: this.api.getSubjects(),
      questionSets: this.api.getQuestionSets(),
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe((results) => {
      this.boards.set(results.boards);
      this.classes.set(results.classes);
      this.subjects.set(results.subjects);
      this.questionSets.set(results.questionSets);
      this.availableSets.set(results.questionSets);
      this.visibleSubjects.set(results.subjects);
      this.nodes.set(createNodes(this.baseNodes()));
      if (results.subjects.length === 1) {
        this.form.controls.subjectId.setValue(results.subjects[0].id);
        this.loadWorkflows();
      }
    });
  }

  typeName(type: QuestionSetType): string {
    return QuestionSetType[type];
  }

  nodeTypeLabel(data: FlowNodeData): string {
    if (data.kind === 'decision') return 'BRANCH DECISION';
    if (data.kind === 'start') return 'WORKFLOW ENTRY';
    if (data.kind === 'end') return 'WORKFLOW EXIT';
    return `${data.questionSetType ?? 'Main'} QUESTION SET`;
  }

  statusName(status: EntityStatus): string {
    return EntityStatus[status];
  }

  setSelectedSet(event: Event): void {
    this.selectedSetId.set((event.target as HTMLSelectElement).value);
  }

  addNode(type: QuestionSetType): void {
    this.workflowMessage.set('');
    const selected = this.questionSets().find((set) => set.id === this.selectedSetId());
    const set = selected?.type === type ? selected : this.questionSets().find((candidate) => candidate.type === type);
    if (!set) {
      this.availableSets.set(this.questionSets().filter((candidate) => candidate.type === type));
      this.workflowMessage.set(`No ${this.typeName(type)} question set is available for this subject.`);
      return;
    }
    const duplicate = this.nodes().some((node) => node.data().questionSetId === set.id);
    if (duplicate) return;
    const offset = this.nodes().length * 45;
    const node = createNodes<FlowNodeData>([{
      id: crypto.randomUUID(),
      point: { x: 70 + offset, y: 80 + offset },
      data: {
        kind: 'questionSet',
        questionSetId: set.id,
        label: set.title,
        type: set.type,
        questionSetType: set.type === QuestionSetType.Booster ? 'Booster' : 'Main',
      },
    }]);
    this.nodes.update((current) => [...current, ...node]);
    this.availableSets.set(this.questionSets().filter((candidate) => !this.nodes().some((existing) => existing.data().questionSetId === candidate.id)));
    if (this.flowShell) this.feedback.enter(this.flowShell.nativeElement);
  }

  connectNodes(connection: Connection): void {
    this.workflowMessage.set('');
    if (connection.source === connection.target) return;
    const duplicate = this.edges().some((edge) => edge.source === connection.source && edge.target === connection.target);
    if (duplicate) return;
    const target = this.nodes().find((node) => node.id === connection.target);
    const defaultRule: BranchRule = target?.data().questionSetType === 'Booster' ? 'weakSkillCount' : 'passScore';
    const threshold = this.form.controls.thresholdPercent.value;
    const edge = createEdge<FlowEdgeData>({
      id: crypto.randomUUID(),
      ...connection,
      data: this.edgeData(defaultRule, threshold),
    });
    this.edges.update((current) => [...current, edge]);
  }

  updateEdgeRule(edge: Edge<FlowEdgeData>, event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    if (!edge.data) return;
    const rule: BranchRule = value === 'weakSkillCount' ? 'weakSkillCount' : 'passScore';
    edge.data.set(this.edgeData(rule, this.form.controls.thresholdPercent.value));
  }

  updateThreshold(): void {
    const threshold = this.form.controls.thresholdPercent.value;
    if (threshold < 0 || threshold > 100) return;
    const decision = this.nodes().find((node) => node.data().kind === 'decision');
    if (decision?.data) decision.data.set({ ...decision.data(), thresholdPercent: threshold, label: `Score ≥ ${threshold}%?` });
    for (const edge of this.edges()) {
      if (edge.data && edge.data().rule === 'passScore') edge.data.set(this.edgeData('passScore', threshold));
    }
  }

  removeEdge(id: string): void {
    this.edges.update((current) => current.filter((edge) => edge.id !== id));
  }

  endpointLabel(id: string): string {
    return this.nodes().find((node) => node.id === id)?.data().label ?? 'Question set';
  }

  private edgeData(rule: BranchRule, threshold: number): FlowEdgeData {
    return rule === 'passScore'
      ? { rule, threshold, condition: `score >= ${threshold}`, label: `Pass score ≥ ${threshold}%` }
      : { rule, threshold: 2, condition: 'weakSkillCount >= 2', label: 'weakSkillCount ≥ 2 · Needs Booster' };
  }

  private baseNodes(): StaticNode<FlowNodeData>[] {
    return [
      { id: 'start', point: { x: 25, y: 145 }, data: { kind: 'start', label: 'Start' } },
      {
        id: 'decision',
        point: { x: 390, y: 145 },
        data: { kind: 'decision', label: 'Score ≥ 80%?', thresholdPercent: 80 },
      },
      { id: 'complete', point: { x: 700, y: 55 }, data: { kind: 'end', label: 'Complete' } },
    ];
  }

  filterSubjects(): void {
    const { boardId, classLevelId } = this.form.getRawValue();
    const results = this.subjects().filter((subject) =>
      (!boardId || subject.boardId === boardId) && (!classLevelId || subject.classLevelId === classLevelId),
    );
    this.visibleSubjects.set(results);
    if (!results.some((subject) => subject.id === this.form.controls.subjectId.value)) {
      this.form.controls.subjectId.setValue('');
    }
    this.availableSets.set(this.questionSets().filter((set) => results.some((subject) => subject.id === set.subjectId)));
    this.loadWorkflows();
  }

  loadWorkflows(): void {
    const subjectId = this.form.controls.subjectId.value;
    this.availableSets.set(this.questionSets().filter((set) => !subjectId || set.subjectId === subjectId));
    if (!subjectId) {
      this.workflows.set([]);
      return;
    }
    this.api.getWorkflows(subjectId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe((workflows) => this.workflows.set(workflows));
  }

  selectWorkflow(event: Event): void {
    this.workflowMessage.set('');
    const id = (event.target as HTMLSelectElement).value;
    if (!id) {
      this.newWorkflow();
      return;
    }
    const workflow = this.workflows().find((candidate) => candidate.id === id);
    if (!workflow) return;
    this.activeWorkflowId.set(workflow.id);
    this.activeStatus.set(workflow.status);
    this.selectedSetId.set('');
    this.form.patchValue({
      title: workflow.title,
      description: workflow.description ?? '',
      boardId: workflow.boardId,
      classLevelId: workflow.classLevelId,
      subjectId: workflow.subjectId,
    });
    this.filterSubjects();
    try {
      const restoredNodes = this.decodeNodes(workflow.nodes);
      this.nodes.set(createNodes(restoredNodes));
      this.edges.set(createEdges(this.decodeEdges(workflow.edges, restoredNodes)));
      const threshold = restoredNodes.find((node) => node.data?.kind === 'decision')?.data?.thresholdPercent;
      if (threshold !== undefined) this.form.controls.thresholdPercent.setValue(threshold);
      this.availableSets.set(this.questionSets().filter((set) => !this.nodes().some((node) => node.data().questionSetId === set.id)));
      if (this.flowShell) this.feedback.enter(this.flowShell.nativeElement);
    } catch (error) {
      this.nodes.set(createNodes(this.baseNodes()));
      this.edges.set(createEdges<FlowEdgeData>([]));
      this.workflowMessage.set(error instanceof Error ? error.message : 'Saved workflow graph could not be loaded.');
    }
  }

  newWorkflow(): void {
    this.workflowMessage.set('');
    this.activeWorkflowId.set(null);
    this.activeStatus.set(EntityStatus.Draft);
    this.form.reset({ title: '', description: '', boardId: '', classLevelId: '', subjectId: '', thresholdPercent: 80 });
    this.nodes.set(createNodes(this.baseNodes()));
    this.edges.set(createEdges<FlowEdgeData>([]));
    this.availableSets.set(this.questionSets());
  }

  saveWorkflow(): void {
    this.workflowMessage.set('');
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.workflowMessage.set('Complete the workflow title, board, class and subject before saving.');
      return;
    }
    if (!this.nodes().some((node) => node.data().kind === 'questionSet')) {
      this.workflowMessage.set('Add at least one Main or Booster question set node before saving.');
      return;
    }
    this.updateThreshold();
    const values = this.form.getRawValue();
    const create: CreateWorkflowRequest = {
      boardId: values.boardId,
      classLevelId: values.classLevelId,
      subjectId: values.subjectId,
      title: values.title.trim(),
      description: values.description.trim() || null,
      nodes: this.serialize(toStaticNodes(this.nodes())),
      edges: this.serialize(toStaticEdges(this.edges())),
    };
    const id = this.activeWorkflowId();
    const request: Observable<WorkflowGraphDto> = id
      ? this.api.updateWorkflow(id, { ...create, status: this.activeStatus() } satisfies UpdateWorkflowRequest)
      : this.api.createWorkflow(create);
    this.saving.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (workflow) => {
        this.saving.set(false);
        this.workflowMessage.set('');
        this.activeWorkflowId.set(workflow.id);
        this.activeStatus.set(workflow.status);
        this.loadWorkflows();
      },
      error: () => this.saving.set(false),
    });
  }

  publishWorkflow(): void {
    const id = this.activeWorkflowId();
    if (!id) return;
    const decision = this.nodes().find((node) => node.data().kind === 'decision');
    if (!decision) {
      this.workflowMessage.set('A score decision node is required before publishing this workflow.');
      return;
    }
    const outgoing = this.edges().filter((edge) => edge.source === decision.id);
    const targetsBooster = (edge: Edge<FlowEdgeData>) =>
      this.nodes().find((node) => node.id === edge.target)?.data().questionSetType === 'Booster';
    const hasPassPath = outgoing.some((edge) => edge.data?.().rule === 'passScore' && !targetsBooster(edge));
    const hasBoosterPath = outgoing.some((edge) => edge.data?.().rule === 'weakSkillCount' && targetsBooster(edge));
    if (!hasPassPath || !hasBoosterPath) {
      this.workflowMessage.set('Connect the decision node to a pass destination and a Booster node, then set the rules to passScore and weakSkillCount.');
      return;
    }
    this.api.publishWorkflow(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (workflow) => {
        this.activeStatus.set(workflow.status);
        this.loadWorkflows();
      },
      error: () => this.workflowMessage.set('Workflow publishing failed. Review the API error details above.'),
    });
  }

  private serialize(value: unknown): JsonValue {
    const text = JSON.stringify(value);
    if (text === undefined) throw new Error('Workflow graph could not be serialized.');
    return JSON.parse(text) as JsonValue;
  }

  private decodeNodes(value: JsonValue): StaticNode<FlowNodeData>[] {
    if (!Array.isArray(value)) throw new Error('Saved workflow node data is not an array.');
    return value.map((entry) => {
      if (!this.isRecord(entry) || typeof entry['id'] !== 'string' || !this.isRecord(entry['point']) || !this.isRecord(entry['data'])) {
        throw new Error('Saved workflow contains an invalid node.');
      }
      const { id, point, data } = entry;
      const { x, y } = point;
      const label = data['label'];
      const kindValue = data['kind'];
      const questionSetId = data['questionSetId'];
      const questionSetType = data['questionSetType'];
      const kind: FlowNodeKind = kindValue === 'start' || kindValue === 'decision' || kindValue === 'end' || kindValue === 'questionSet'
        ? kindValue
        : typeof questionSetId === 'string' ? 'questionSet' : 'end';
      if (typeof x !== 'number' || typeof y !== 'number' || typeof label !== 'string') {
        throw new Error('Saved workflow node fields are incomplete.');
      }
      if (kind === 'questionSet' && (typeof questionSetId !== 'string' || (questionSetType !== 'Main' && questionSetType !== 'Booster'))) {
        throw new Error('Saved question-set nodes require a question set ID and Main/Booster type.');
      }
      const thresholdPercent = data['thresholdPercent'];
      if (kind === 'decision' && thresholdPercent !== undefined && typeof thresholdPercent !== 'number') {
        throw new Error('Saved decision nodes contain an invalid passing threshold.');
      }
      const nodeData: FlowNodeData = {
        kind,
        label,
        ...(kind === 'questionSet' && typeof questionSetId === 'string'
          ? {
              questionSetId,
              questionSetType: questionSetType as 'Main' | 'Booster',
              type: questionSetType === 'Booster' ? QuestionSetType.Booster : QuestionSetType.Main,
            }
          : {}),
        ...(kind === 'decision' ? { thresholdPercent: typeof thresholdPercent === 'number' ? thresholdPercent : 80 } : {}),
      };
      return { id, point: { x, y }, data: nodeData };
    });
  }

  private decodeEdges(value: JsonValue, nodes: StaticNode<FlowNodeData>[]): StaticEdge<FlowEdgeData>[] {
    if (!Array.isArray(value)) throw new Error('Saved workflow edge data is not an array.');
    return value.map((entry) => {
      if (!this.isRecord(entry)) throw new Error('Saved workflow contains an invalid edge.');
      const id = entry['id'];
      const source = entry['source'];
      const target = entry['target'];
      const data = entry['data'];
      if (typeof id !== 'string' || typeof source !== 'string' || typeof target !== 'string') {
        throw new Error('Saved workflow edge fields are incomplete.');
      }
      const dataRecord = this.isRecord(data) ? data : {};
      const label = dataRecord['label'];
      const condition = dataRecord['condition'];
      const targetIsBooster = nodes.find((node) => node.id === target)?.data?.questionSetType === 'Booster';
      const rule: BranchRule = dataRecord['rule'] === 'weakSkillCount' || targetIsBooster || (typeof label === 'string' && label.toLowerCase().includes('booster'))
        ? 'weakSkillCount'
        : 'passScore';
      const threshold = dataRecord['threshold'];
      return {
        id,
        source,
        target,
        data: {
          rule,
          threshold: typeof threshold === 'number' ? threshold : rule === 'passScore' ? 80 : 2,
          condition: typeof condition === 'string' ? condition : rule === 'passScore' ? 'score >= 80' : 'weakSkillCount >= 2',
          label: typeof label === 'string' ? label : rule === 'passScore' ? 'Pass score ≥ 80%' : 'weakSkillCount ≥ 2 · Needs Booster',
        },
      };
    });
  }

  private isRecord(value: JsonValue): value is { [key: string]: JsonValue } {
    return typeof value === 'object' && value !== null && !Array.isArray(value);
  }
}
