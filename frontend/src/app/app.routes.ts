import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'admin' },
  {
    path: 'admin',
    loadChildren: () => import('./features/admin/admin.routes').then((routes) => routes.ADMIN_ROUTES),
  },
  {
    path: 'student',
    loadChildren: () =>
      import('./features/student/student.routes').then((routes) => routes.STUDENT_ROUTES),
  },
  {
    path: 'parent-dashboard',
    loadComponent: () =>
      import('./features/parent-dashboard/parent-dashboard.component').then(
        (component) => component.ParentDashboardComponent,
      ),
  },
  { path: '**', redirectTo: 'admin' },
];
