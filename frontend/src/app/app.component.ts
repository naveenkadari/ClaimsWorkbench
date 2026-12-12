import { Component, OnInit, inject, signal } from '@angular/core';
import { ClaimsService, errorMessage } from './claims.service';
import { ClaimSummary } from './models';

@Component({
  selector: 'app-root',
  standalone: true,
  template: `
    <h1>Claims Workbench</h1>
    @if (error()) {
      <p style="color:red">{{ error() }}</p>
    }
    <ul>
      @for (c of claims(); track c.claimNumber) {
        <li>{{ c.claimNumber }} - {{ c.status }} - exposure {{ c.outstandingExposure }}</li>
      }
    </ul>
  `
})
export class AppComponent implements OnInit {
  private api = inject(ClaimsService);
  claims = signal<ClaimSummary[]>([]);
  error = signal('');

  ngOnInit() {
    this.api.list().subscribe({
      next: data => this.claims.set(data),
      error: err => this.error.set(errorMessage(err))
    });
  }
}