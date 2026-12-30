import { Routes } from '@angular/router';
import { studentAuthGuard, studentOnboardingGuard } from '../../core/guards/student-auth.guard';

export const STUDENT_ROUTES: Routes = [
  {
    path: 'login',
    loadComponent: () =>
      import('./student-login.component').then((component) => component.StudentLoginComponent),
  },
  {
    path: 'onboarding',
    canActivate: [studentOnboardingGuard],
    loadComponent: () =>
      import('./student-onboarding.component').then((component) => component.StudentOnboardingComponent),
  },
  {
    path: '',
    canActivate: [studentAuthGuard],
    loadComponent: () =>
      import('./student-home.component').then((component) => component.StudentHomeComponent),
  },
  {
    path: 'test/:questionSetId',
    canActivate: [studentAuthGuard],
    loadComponent: () =>
      import('./student-test-runner.component').then((component) => component.StudentTestRunnerComponent),
  },
  {
    path: 'attempts/:attemptId',
    canActivate: [studentAuthGuard],
    loadComponent: () =>
      import('./student-result.component').then((component) => component.StudentResultComponent),
  },
];
