import { Injectable, signal } from '@angular/core';

const KEY = 'workbench.adjuster';

/** Fixed list for now. A real system would load adjusters from an identity service. */
export const ADJUSTERS = ['Priya', 'Arjun'];

@Injectable({ providedIn: 'root' })
export class SessionService {
  readonly adjusters = ADJUSTERS;

  /** The adjuster currently using the workbench. */
  readonly adjuster = signal(this.load());

  set(name: string) {
    if (!ADJUSTERS.includes(name)) return;
    this.adjuster.set(name);
    try { localStorage.setItem(KEY, name); } catch { /* storage unavailable: keep in memory */ }
  }

  private load(): string {
    try {
      const saved = localStorage.getItem(KEY);
      return saved && ADJUSTERS.includes(saved) ? saved : ADJUSTERS[0];
    } catch {
      return ADJUSTERS[0];
    }
  }
}