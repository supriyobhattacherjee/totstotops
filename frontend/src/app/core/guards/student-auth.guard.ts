import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { StudentAuthService } from '../services/student-auth.service';

export const studentAuthGuard: CanActivateFn = () => {
  const auth = inject(StudentAuthService);
  const router = inject(Router);

  if (!auth.isAuthenticated()) {
    return router.createUrlTree(['/student/login']);
  }
  if (auth.mustCompleteOnboarding()) {
    return router.createUrlTree(['/student/onboarding']);
  }
  return true;
};

export const studentOnboardingGuard: CanActivateFn = () => {
  const auth = inject(StudentAuthService);
  const router = inject(Router);

  if (!auth.isAuthenticated()) {
    return router.createUrlTree(['/student/login']);
  }
  if (!auth.mustCompleteOnboarding()) {
    return router.createUrlTree(['/student']);
  }
  return true;
};
