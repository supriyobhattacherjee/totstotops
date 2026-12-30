import { Routes } from '@angular/router';
import { AdminShellComponent } from './admin-shell.component';

export const ADMIN_ROUTES: Routes = [
  {
    path: '',
    component: AdminShellComponent,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'overview' },
      {
        path: 'overview',
        loadComponent: () =>
          import('./overview.component').then((component) => component.OverviewComponent),
      },
      {
        path: 'students',
        loadComponent: () =>
          import('./students-manager.component').then((component) => component.StudentsManagerComponent),
      },
      {
        path: 'catalog/:resource',
        loadComponent: () =>
          import('./catalog-manager.component').then((component) => component.CatalogManagerComponent),
      },
      {
        path: 'workflows',
        loadComponent: () =>
          import('./workflow-builder.component').then((component) => component.WorkflowBuilderComponent),
      },
    ],
  },
];
