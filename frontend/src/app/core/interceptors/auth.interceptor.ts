import { HttpInterceptorFn } from '@angular/common/http';

const TOKEN_KEY = 'totstotops.studentAuthToken';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (
    request.url.startsWith('/api/auth/student') ||
    request.url.startsWith('/api/student')
  ) {
    let token: string | null = null;
    try {
      token = localStorage.getItem(TOKEN_KEY);
    } catch {
      token = null;
    }
    if (token) {
      return next(
        request.clone({
          setHeaders: { Authorization: `Bearer ${token}` },
        }),
      );
    }
  }
  return next(request);
};
