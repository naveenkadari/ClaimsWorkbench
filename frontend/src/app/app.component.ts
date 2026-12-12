import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { SessionService } from './session.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, FormsModule],
  template: `
    <nav class="topbar">
      <span class="brand">Claims Workbench</span>
      <a routerLink="/" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }">Claims</a>
      <a routerLink="/claims/new" routerLinkActive="active">New claim</a>
      <a routerLink="/exposure" routerLinkActive="active">Exposure</a>
      <span class="spacer"></span>
      <label>
        Adjuster
        <select [ngModel]="session.adjuster()" (ngModelChange)="session.set($event)">
          @for (a of session.adjusters; track a) {
            <option [value]="a">{{ a }}</option>
          }
        </select>
      </label>
    </nav>
    <main class="page">
      <router-outlet />
    </main>
  `
})
export class AppComponent {
  session = inject(SessionService);
}