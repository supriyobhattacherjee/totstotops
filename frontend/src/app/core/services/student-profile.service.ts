import { Injectable, signal } from '@angular/core';

const STORAGE_ID_KEY = 'totstotops.studentId';
const STORAGE_NAME_KEY = 'totstotops.studentDisplayName';

@Injectable({ providedIn: 'root' })
export class StudentProfileService {
  readonly studentId = signal<string>(this.loadOrCreateStudentId());
  readonly displayName = signal<string>(this.loadDisplayName());

  setDisplayName(name: string): void {
    const cleaned = name.trim().slice(0, 150);
    this.displayName.set(cleaned);
    try {
      if (cleaned) localStorage.setItem(STORAGE_NAME_KEY, cleaned);
      else localStorage.removeItem(STORAGE_NAME_KEY);
    } catch {
      // Ignore storage errors in restricted browsing contexts.
    }
  }

  private loadOrCreateStudentId(): string {
    try {
      const existing = localStorage.getItem(STORAGE_ID_KEY);
      if (existing && /^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i.test(existing)) {
        return existing;
      }
      const created = this.generateUuid();
      localStorage.setItem(STORAGE_ID_KEY, created);
      return created;
    } catch {
      return this.generateUuid();
    }
  }

  private loadDisplayName(): string {
    try {
      return localStorage.getItem(STORAGE_NAME_KEY) ?? '';
    } catch {
      return '';
    }
  }

  private generateUuid(): string {
    if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
      return crypto.randomUUID();
    }
    return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (char) => {
      const rand = (Math.random() * 16) | 0;
      const value = char === 'x' ? rand : (rand & 0x3) | 0x8;
      return value.toString(16);
    });
  }
}
