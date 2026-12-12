import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ClaimsService, errorMessage } from '../claims.service';
import { ClaimStatus, ClaimSummary } from '../models';
import { SessionService } from '../session.service';

@Component({
  selector: 'app-claim-list',
  standalone: true,
  imports: [RouterLink, FormsModule, DecimalPipe, DatePipe],
  template: `
    <div class="page-head">
      <h2>Caseload</h2>
        <div>
        @if (lastLoaded()) {
          <span class="muted">Last refreshed {{ lastLoaded() | date: 'mediumTime' }}</span>
        }
        <button (click)="load()" [disabled]="loading()">Refresh</button>
        <button class="primary" routerLink="/claims/new">+ New claim</button>
      </div>
    </div>

    <div class="cards">
      <div class="card">
        <span class="label">Open claims (in this view)</span>
        <span class="big">{{ openCount() }}</span>
      </div>
      <div class="card">
        <span class="label">Outstanding exposure (in this view)</span>
        <span class="big">{{ totalExposure() | number: '1.0-0' }}</span>
      </div>
    </div>

    <div class="filters">
      <label>
        Status
        <select [ngModel]="statusFilter" (ngModelChange)="statusFilter = $event; load()">
          <option value="">All</option>
          @for (s of statuses; track s) {
            <option [value]="s">{{ s }}</option>
          }
        </select>
      </label>
      <label>
        <input type="checkbox" [ngModel]="mineOnly" (ngModelChange)="mineOnly = $event; load()" />
        Only my claims ({{ session.adjuster() }})
      </label>
    </div>

    @if (error()) {
      <div class="banner error">
        {{ error() }}
        <button (click)="load()">Retry</button>
      </div>
    }

    @if (loading() && claims().length === 0) {
      <p class="muted">Loading claims...</p>
    } @else if (!error() && claims().length === 0) {
      <p class="muted">No claims match these filters.</p>
    } @else if (claims().length > 0) {
      <table>
        <thead>
          <tr>
            <th>Claim</th>
            <th>Status</th>
            <th>Type</th>
            <th>Market</th>
            <th>Adjuster</th>
            <th>Claimant</th>
            <th class="num">Exposure</th>
          </tr>
        </thead>
        <tbody>
          @for (c of claims(); track c.claimNumber) {
            <tr [class.closed]="!c.isOpen">
              <td><a [routerLink]="['/claims', c.claimNumber]">{{ c.claimNumber }}</a></td>
              <td><span [class]="'badge ' + c.status">{{ c.status }}</span></td>
              <td>{{ c.type }}</td>
              <td>{{ c.market }}</td>
              <td>{{ c.adjuster }}</td>
              <td>{{ c.claimantName }}</td>
              <td class="num">
                {{ c.outstandingExposure | number: '1.0-0' }}
                @if (c.exceedsPolicyLimit) {
                  <span class="flag" title="Estimate exceeds policy limit">!</span>
                }
              </td>
            </tr>
          }
        </tbody>
      </table>
    }
  `
})
export class ClaimListComponent implements OnInit {
  private api = inject(ClaimsService);
  session = inject(SessionService);

  claims = signal<ClaimSummary[]>([]);
  loading = signal(false);
  error = signal('');
  lastLoaded = signal<Date | null>(null);

  statusFilter: ClaimStatus | '' = '';
  mineOnly = false;
  statuses: ClaimStatus[] = ['Submitted', 'UnderReview', 'Approved', 'Rejected', 'Settled', 'Closed'];

  openCount = computed(() => this.claims().filter(c => c.isOpen).length);
  totalExposure = computed(() => this.claims().reduce((sum, c) => sum + c.outstandingExposure, 0));

  ngOnInit() {
    this.load();
  }

  load() {
    this.loading.set(true);
    this.error.set('');
    const adjuster = this.mineOnly ? this.session.adjuster() : '';

    this.api.list(this.statusFilter, adjuster).subscribe({
      next: data => {
        this.claims.set(data);
        this.lastLoaded.set(new Date());
        this.loading.set(false);
      },
      error: err => {
        this.error.set(errorMessage(err));
        this.loading.set(false);
      }
    });
  }
}