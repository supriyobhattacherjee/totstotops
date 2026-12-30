import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  selector: 'app-admin-shell',
  template: `
    <div class="admin-layout">
      <aside class="sidebar">
        <a class="brand" routerLink="/admin/overview">
          <span class="brand-mark">T</span>
          <span>Tots<span class="brand-light">ToTops</span><small>LEARNING CONSOLE</small></span>
        </a>
        <div class="nav-label">WORKSPACE</div>
        <nav aria-label="Admin navigation">
          <a routerLink="/admin/overview" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }">
            <span class="nav-icon">⌂</span> Overview
          </a>
          <a routerLink="/admin/students" routerLinkActive="active">
            <span class="nav-icon">☺</span> Students
          </a>
          <div class="nav-label">CURRICULUM</div>
          @for (item of catalogLinks; track item.path) {
            <a [routerLink]="['/admin/catalog', item.path]" routerLinkActive="active">
              <span class="nav-icon">{{ item.icon }}</span> {{ item.label }}
            </a>
          }
          <a routerLink="/admin/workflows" routerLinkActive="active">
            <span class="nav-icon">⤳</span> Learning workflows
          </a>
        </nav>
        <div class="sidebar-foot">
          <span class="avatar">AD</span>
          <span>Administrator<small>Curriculum team</small></span>
          <span class="more">···</span>
        </div>
      </aside>
      <main class="main-area">
        <header class="topbar">
          <div class="breadcrumbs">TotsToTops <span>/</span> Admin workspace</div>
          <div class="top-actions">
            <a routerLink="/student" style="color:#256b83;font-weight:700;margin-right:10px">Student Portal →</a>
            <a routerLink="/parent-dashboard" style="color:#256b83;font-weight:700;margin-right:14px">Parent View →</a>
            CURRICULUM API
          </div>
        </header>
        <section class="page-content"><router-outlet /></section>
      </main>
    </div>
  `,
  styles: `
    :host { display: block; min-height: 100vh; }
    .admin-layout { min-height: 100vh; display: grid; grid-template-columns: 252px minmax(0, 1fr); }
    .sidebar { background: #102b46; color: #d3e2ef; min-height: 100vh; padding: 26px 15px 16px; display: flex; flex-direction: column; }
    .brand { display: flex; align-items: center; gap: 12px; color: #fff; font-size: 15px; font-weight: 750; padding: 0 11px 38px; letter-spacing: -.3px; }
    .brand-mark { width: 35px; height: 35px; display: grid; place-items: center; border-radius: 11px; background: #73cfad; color: #103653; font-size: 19px; }
    .brand-light { font-weight: 400; }.brand small { display: block; margin-top: 5px; font-size: 8px; letter-spacing: 1.4px; color: #8ca4b9; }
    nav { display: grid; gap: 4px; }
    nav a { display: flex; align-items: center; gap: 13px; padding: 10px 12px; color: #bdcddd; border-radius: 8px; font-size: 13px; transition: background .15s, color .15s; }
    nav a:hover, nav a.active { background: #234663; color: #fff; }
    nav a.active { box-shadow: inset 3px 0 #72d0ae; }
    .nav-icon { display: inline-grid; place-items: center; width: 18px; color: #82a8bf; font-size: 17px; }
    .nav-label { padding: 17px 12px 7px; color: #7e9ab0; font-size: 9px; font-weight: 800; letter-spacing: 1.3px; }
    .sidebar-foot { margin-top: auto; padding: 15px 9px 0; border-top: 1px solid #2a4761; display: flex; align-items: center; gap: 10px; font-size: 11px; color: #fff; }
    .sidebar-foot small { display: block; color: #94aabd; margin-top: 3px; font-size: 10px; }
    .avatar { display: grid; place-items: center; width: 32px; height: 32px; border-radius: 50%; background: #d8e9e9; color: #286254; font-weight: 800; }
    .more { margin-left: auto; font-size: 20px; }
    .main-area { min-width: 0; }
    .topbar { height: 66px; padding: 0 34px; display: flex; align-items: center; justify-content: space-between; background: #fff; border-bottom: 1px solid #e8edf3; }
    .breadcrumbs { color: #8695a7; font-size: 12px; }.breadcrumbs span { margin: 0 8px; color: #bdc7d2; }
    .top-actions { display: flex; gap: 8px; align-items: center; font-size: 11px; color: #6a7d90; }
    .page-content { padding: 30px 34px 50px; max-width: 1600px; margin: auto; }
    @media (max-width: 800px) { .admin-layout { grid-template-columns: 1fr; } .sidebar { min-height: auto; padding: 15px; } .brand { padding-bottom: 15px; } nav { grid-template-columns: repeat(2, minmax(0, 1fr)); } .nav-label { grid-column: 1 / -1; } .sidebar-foot { display: none; } .topbar { padding: 0 18px; } .page-content { padding: 22px 18px; } }
  `,
})
export class AdminShellComponent {
  readonly catalogLinks = [
    { path: 'boards', label: 'Boards', icon: '▦' },
    { path: 'classes', label: 'Classes', icon: '▤' },
    { path: 'subjects', label: 'Subjects', icon: '◈' },
    { path: 'skill-tags', label: 'Skill tags', icon: '⌗' },
    { path: 'question-sets', label: 'Question sets', icon: '▣' },
    { path: 'questions', label: 'Questions', icon: '☷' },
  ];
}
