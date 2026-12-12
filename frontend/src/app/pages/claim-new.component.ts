import { DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ClaimsService, errorMessage } from '../claims.service';
import { ClaimType, Policy } from '../models';
import { SessionService } from '../session.service';

@Component({
  selector: 'app-claim-new',
  standalone: true,
  imports: [FormsModule, RouterLink, DecimalPipe],
  template: `
    <a class="back" routerLink="/">&larr; Back to caseload</a>
    <div class="page-head"><h2>New claim</h2></div>

    @if (error()) {
      <div class="banner error">{{ error() }}</div>
    }

    <div class="panel">
      @if (policies().length === 0 && !error()) {
        <p class="muted">Loading policies...</p>
      } @else {
        <div class="grid2">
          <label>
            Policy<br />
            <select [(ngModel)]="policyNumber" style="width:100%">
              <option value="">Select a policy...</option>
              @for (p of policies(); track p.policyNumber) {
                <option [value]="p.policyNumber">
                  {{ p.policyNumber }} - {{ p.holderName }} ({{ p.market }})
                </option>
              }
            </select>
          </label>

          <label>
            Claim type<br />
            <select [(ngModel)]="type" style="width:100%">
              <option value="Motor">Motor</option>
              <option value="Property">Property</option>
            </select>
          </label>

          <label>
            Claimant name<br />
            <input [(ngModel)]="claimantName" style="width:100%" />
          </label>

          <label>
            Claimant phone<br />
            <input [(ngModel)]="claimantPhone" style="width:100%" />
          </label>

          <label>
            Estimated amount<br />
            <input type="number" min="0" [(ngModel)]="estimate" style="width:100%" />
          </label>

                    <label>
            Assign to adjuster<br />
            <select [(ngModel)]="adjuster" style="width:100%">
              @for (a of adjusters; track a) {
                <option [value]="a">{{ a }}</option>
              }
            </select>
          </label>
        </div>

        <label style="display:block; margin-top:12px">
          Description<br />
          <textarea [(ngModel)]="description" rows="3" style="width:100%"></textarea>
        </label>

        @if (selectedPolicy(); as p) {
          <p class="muted">
            Policy limit: {{ p.coverageLimit | number: '1.0-0' }}.
          </p>
          @if (estimate && estimate > p.coverageLimit) {
            <div class="banner warn">
              This estimate exceeds the policy limit. The claim can still be created,
              but the payout will be capped at {{ p.coverageLimit | number: '1.0-0' }}.
            </div>
          }
        }

        <div class="row">
          <button class="primary" [disabled]="!isValid() || saving()" (click)="submit()">
            {{ saving() ? 'Creating...' : 'Create claim' }}
          </button>
          <a routerLink="/">Cancel</a>
        </div>
      }
    </div>
  `
})
export class ClaimNewComponent implements OnInit {
  private api = inject(ClaimsService);
  private router = inject(Router);
  private session = inject(SessionService);

  policies = signal<Policy[]>([]);
  saving = signal(false);
  error = signal('');

  policyNumber = '';
  type: ClaimType = 'Motor';
  claimantName = '';
  claimantPhone = '';
  description = '';
  estimate: number | null = null;
  adjuster = this.session.adjuster();
  adjusters = this.session.adjusters;

  ngOnInit() {
    this.api.policies().subscribe({
      next: data => this.policies.set(data),
      error: err => this.error.set(errorMessage(err))
    });
  }

  selectedPolicy(): Policy | undefined {
    return this.policies().find(p => p.policyNumber === this.policyNumber);
  }

  isValid(): boolean {
    return !!this.policyNumber
      && !!this.claimantName.trim()
      && !!this.description.trim()
      && !!this.estimate && this.estimate > 0;
  }

  submit() {
    this.saving.set(true);
    this.error.set('');

    this.api.create({
      policyNumber: this.policyNumber,
      claimantName: this.claimantName,
      claimantPhone: this.claimantPhone,
      type: this.type,
      description: this.description,
      estimatedAmount: this.estimate!,
      adjuster: this.adjuster
    }).subscribe({
      next: claim => this.router.navigate(['/claims', claim.claimNumber]),
      error: err => {
        this.error.set(errorMessage(err));
        this.saving.set(false);
      }
    });
  }
}