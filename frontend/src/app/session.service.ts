import { Injectable, signal } from '@angular/core';

const KEY = 'workbench.adjuster';

@Injectable({ providedIn: 'root' })
export class SessionService {
  /** The adjuster currently using the workbench. */
  readonly adjuster = signal(this.load());

  set(name: string) {
    this.adjuster.set(name);
    try { localStorage.setItem(KEY, name); } catch { /* storage unavailable: keep in memory */ }
  }

  private load(): string {
    try { return localStorage.getItem(KEY) || 'Priya'; } catch { return 'Priya'; }
  }
}