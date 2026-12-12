import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ClaimsService, errorMessage } from '../claims.service';
import { Exposure } from '../models';

interface Row { name: string; amount: number; percent: number; }

function toRows(data: Record<string, number>, total: number): Row[] {
  return Object.entries(data)
    .map(([name, amount]) => ({ name, amount, percent: total > 0 ? (amount / total) * 100 : 0 }))
    .sort((a, b) => b.amount - a.amount);
}

@Component({
  selector: 'app-exposure',
  standalone: true,
  imports: [RouterLink, DecimalPipe, DatePipe],
  template: `
    <div class="page-head">
      <h2>Outstanding liability exposure</h2>
      <div>
        @if (lastLoaded()) {
          <span class="muted">Last refreshed {{ lastLoaded() | date: 'mediumTime' }}</span>
        }
        <button (click)="load()" [disabled]="loading()">Refresh</button>
      </div>
    </div>

    @if (error()) {
      <div class="banner error">
        {{ error() }}
        <button (click)="load()">Retry</button>
      </div>
    }

    @if (loading() && !data()) {
      <p class="muted">Loading exposure...</p>
    }

    @if (data(); as d) {
      <div class="cards">
        <div class="card">
          <span class="label">Open claims</span>
          <span class="big">{{ d.openClaims }}</span>
        </div>
        <div class="card">
          <span class="label">Total outstanding exposure</span>
          <span class="big">{{ d.totalExposure | number: '1.0-0' }}</span>
        </div>
        <div class="card">
          <span class="label">Claims over policy limit</span>
          <span class="big">{{ d.overLimitClaims.length }}</span>
        </div>
      </div>

      <div class="grid2">
        <div class="panel">
          <h3>By market</h3>
          <table>
            <tbody>
              @for (r of byMarket(); track r.name) {
                <tr>
                  <td>{{ r.name }}</td>
                  <td class="num">{{ r.amount | number: '1.0-0' }}</td>
                  <td style="width:35%">
                    <div style="background:#e5e7eb; border-radius:4px">
                      <div style="background:#1d4ed8; height:10px; border-radius:4px"
                           [style.width.%]="r.percent"></div>
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>

        <div class="panel">
          <h3>By adjuster</h3>
          <table>
            <tbody>
              @for (r of byAdjuster(); track r.name) {
                <tr>
                  <td>{{ r.name }}</td>
                  <td class="num">{{ r.amount | number: '1.0-0' }}</td>
                  <td style="width:35%">
                    <div style="background:#e5e7eb; border-radius:4px">
                      <div style="background:#15803d; height:10px; border-radius:4px"
                           [style.width.%]="r.percent"></div>
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </div>

      <div class="panel">
        <h3>Claims whose estimate exceeds the policy limit</h3>
        @if (d.overLimitClaims.length === 0) {
          <span class="muted">None.</span>
        } @else {
          <table>
            <thead>
              <tr><th>Claim</th><th>Market</th><th>Adjuster</th>
                  <th class="num">Estimate</th><th class="num">Counted exposure</th></tr>
            </thead>
            <tbody>
              @for (c of d.overLimitClaims; track c.claimNumber) {
                <tr>
                  <td><a [routerLink]="['/claims', c.claimNumber]">{{ c.claimNumber }}</a></td>
                  <td>{{ c.market }}</td>
                  <td>{{ c.adjuster }}</td>
                  <td class="num">{{ c.estimatedAmount | number: '1.0-0' }}</td>
                  <td class="num">{{ c.outstandingExposure | number: '1.0-0' }}</td>
                </tr>
              }
            </tbody>
          </table>
        }
        <p class="muted">Exposure counts only the payable amount: the estimate capped at the policy limit, minus what has been paid.</p>
      </div>
    }
  `
})
export class ExposureComponent implements OnInit {
  private api = inject(ClaimsService);

  data = signal<Exposure | null>(null);
  loading = signal(false);
  error = signal('');
  lastLoaded = signal<Date | null>(null);

  byMarket = computed(() => {
    const d = this.data();
    return d ? toRows(d.byMarket, d.totalExposure) : [];
  });

  byAdjuster = computed(() => {
    const d = this.data();
    return d ? toRows(d.byAdjuster, d.totalExposure) : [];
  });

  ngOnInit() {
    this.load();
  }

  load() {
    this.loading.set(true);
    this.error.set('');
    this.api.exposure().subscribe({
      next: d => {
        this.data.set(d);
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