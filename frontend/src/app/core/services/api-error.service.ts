import { Injectable, signal } from '@angular/core';

export interface ApiErrorNotice {
  title: string;
  detail: string;
}

@Injectable({ providedIn: 'root' })
export class ApiErrorService {
  readonly notice = signal<ApiErrorNotice | null>(null);

  report(notice: ApiErrorNotice): void {
    this.notice.set(notice);
  }

  clear(): void {
    this.notice.set(null);
  }
}
