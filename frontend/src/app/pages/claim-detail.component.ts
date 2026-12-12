import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Observable, map, switchMap } from 'rxjs';
import { ClaimsService, errorMessage } from '../claims.service';
import { ClaimDetail, ClaimStatus } from '../models';

@Component({
  selector: 'app-claim-detail',
  standalone: true,
  imports: [RouterLink, FormsModule, DecimalPipe, DatePipe],
  template: `
    <a class="back" routerLink="/">&larr; Back to caseload</a>

    @if (loading()) {
      <p class="muted">Loading claim...</p>
    }

    @if (error()) {
      <div class="banner error">
        {{ error() }}
        <button (click)="reload()">Reload claim</button>
      </div>
    }

    @if (notice(); as n) {
      <div class="banner" [class.ok]="n.kind === 'ok'" [class.warn]="n.kind === 'warn'">{{ n.text }}</div>
    }

    @if (claim(); as c) {
      <div class="page-head">
        <h2>{{ c.claimNumber }} <span [class]="'badge ' + c.status">{{ c.status }}</span></h2>
        <span class="muted">Last updated {{ c.updatedAt | date: 'medium' }}</span>
      </div>

      @if (c.exceedsPolicyLimit) {
        <div class="banner warn">
          Estimate ({{ c.estimatedAmount | number: '1.0-0' }}) exceeds the policy limit
          ({{ c.policyLimit | number: '1.0-0' }}). Payout is capped at {{ c.payableAmount | number: '1.0-0' }}.
        </div>
      }

      <div class="grid2">
        <div class="panel">
          <h3>Claim</h3>
          <dl class="kv">
            <dt>Policy</dt><dd>{{ c.policyNumber }} ({{ c.market }})</dd>
            <dt>Type</dt><dd>{{ c.type }}</dd>
            <dt>Claimant</dt><dd>{{ c.claimantName }} {{ c.claimantPhone }}</dd>
            <dt>Adjuster</dt><dd>{{ c.adjuster }}</dd>
            <dt>Description</dt><dd>{{ c.description }}</dd>
          </dl>
        </div>

        <div class="panel">
          <h3>Money</h3>
          <dl class="kv">
            <dt>Estimate</dt><dd>{{ c.estimatedAmount | number: '1.0-0' }}</dd>
            <dt>Policy limit</dt><dd>{{ c.policyLimit | number: '1.0-0' }}</dd>
            <dt>Payable</dt><dd>{{ c.payableAmount | number: '1.0-0' }}</dd>
            <dt>Paid</dt><dd>{{ c.paidAmount | number: '1.0-0' }}</dd>
            <dt><strong>Outstanding</strong></dt><dd><strong>{{ c.outstandingExposure | number: '1.0-0' }}</strong></dd>
          </dl>
        </div>
      </div>

      <div class="panel">
        <h3>Actions</h3>
        @if (c.allowedNextStatuses.length === 0) {
          <span class="muted">This claim is in a final state. No further status changes.</span>
        } @else {
          <span class="muted">Move this claim to:</span>
          <div class="row">
            @for (s of c.allowedNextStatuses; track s) {
              <button [class.danger]="s === 'Rejected'" [class.primary]="s === 'Approved'"
                      [disabled]="busy()" (click)="changeStatus(s)">{{ s }}</button>
            }
          </div>
        }
      </div>

      @if (c.status === 'Approved') {
        <div class="panel">
          <h3>Record payment</h3>
          <span class="muted">Outstanding: {{ c.outstandingExposure | number: '1.0-0' }}</span>
          <div class="row">
            <input type="number" min="0" placeholder="Amount" [(ngModel)]="paymentAmount" />
            <button [disabled]="busy()" (click)="paymentAmount = c.outstandingExposure">Pay full outstanding</button>
            <button class="primary" [disabled]="busy()" (click)="recordPayment()">Record payment</button>
          </div>
        </div>
      }

      <div class="grid2">
        <div class="panel">
          <h3>Documents ({{ c.documents.length }})</h3>
          @if (c.documents.length === 0) {
            <span class="muted">No documents yet. At least one is required before approval.</span>
          }
          <ul>
            @for (d of c.documents; track $index) {
              <li><strong>{{ d.fileName }}</strong> {{ d.description }}
                <span class="muted">({{ d.addedAt | date: 'short' }})</span></li>
            }
          </ul>
          @if (c.isOpen) {
            <div class="row">
              <input placeholder="File name (e.g. estimate.pdf)" [(ngModel)]="docName" />
              <input placeholder="Description" [(ngModel)]="docDescription" />
              <button [disabled]="busy() || !docName.trim()" (click)="addDocument()">Attach</button>
            </div>
          }
        </div>

        <div class="panel">
          <h3>Repairer messages ({{ c.messages.length }})</h3>
          @if (c.messages.length === 0) {
            <span class="muted">No messages sent yet.</span>
          }
          <ul>
            @for (m of c.messages; track $index) {
              <li>
                <span [class]="'badge ' + m.delivery">{{ m.delivery }}</span>
                to <strong>{{ m.repairer }}</strong>: {{ m.text }}
                @if (m.delivery === 'Failed') {
                  <button [disabled]="busy()" (click)="send(m.repairer, m.text)">Retry</button>
                }
              </li>
            }
          </ul>
          <div class="row">
            <input placeholder="Repairer (e.g. FixIt Garage)" [(ngModel)]="repairer" />
            <input placeholder="Message" [(ngModel)]="messageText" />
            <button [disabled]="busy() || !repairer.trim() || !messageText.trim()"
                    (click)="send(repairer, messageText, true)">
              {{ sending() ? 'Sending...' : 'Send' }}
            </button>
          </div>
        </div>
      </div>

      <div class="panel">
        <h3>Timeline</h3>
        <ul>
          @for (e of c.events; track $index) {
            <li><span class="muted">{{ e.at | date: 'short' }}</span> {{ e.description }}</li>
          }
        </ul>
      </div>
    }
  `
})
export class ClaimDetailComponent implements OnInit {
  private api = inject(ClaimsService);
  private route = inject(ActivatedRoute);

  claim = signal<ClaimDetail | null>(null);
  loading = signal(true);
  busy = signal(false);
  sending = signal(false);
  error = signal('');
  notice = signal<{ kind: 'ok' | 'warn'; text: string } | null>(null);

  claimNumber = '';
  docName = '';
  docDescription = '';
  paymentAmount: number | null = null;
  repairer = '';
  messageText = '';

  ngOnInit() {
    this.claimNumber = this.route.snapshot.paramMap.get('claimNumber') ?? '';
    this.reload();
  }

  reload() {
    this.loading.set(true);
    this.error.set('');
    this.api.get(this.claimNumber).subscribe({
      next: c => { this.claim.set(c); this.loading.set(false); },
      error: err => { this.error.set(errorMessage(err)); this.loading.set(false); }
    });
  }

  changeStatus(status: ClaimStatus) {
    this.run(this.api.changeStatus(this.claimNumber, status), `Status changed to ${status}.`);
  }

  addDocument() {
    this.run(this.api.addDocument(this.claimNumber, this.docName, this.docDescription), 'Document attached.', () => {
      this.docName = '';
      this.docDescription = '';
    });
  }

  recordPayment() {
    if (!this.paymentAmount || this.paymentAmount <= 0) {
      this.error.set('Enter a payment amount greater than zero.');
      return;
    }
    this.run(this.api.recordPayment(this.claimNumber, this.paymentAmount), 'Payment recorded.', () => {
      this.paymentAmount = null;
    });
  }

  /** Sends a message, then reloads the claim so the stored delivery result is shown. */
  send(repairer: string, text: string, clearForm = false) {
    this.busy.set(true);
    this.sending.set(true);
    this.error.set('');
    this.notice.set(null);

    this.api.sendMessage(this.claimNumber, repairer, text).pipe(
      switchMap(msg => this.api.get(this.claimNumber).pipe(map(claim => ({ msg, claim }))))
    ).subscribe({
      next: ({ msg, claim }) => {
        this.claim.set(claim);
        this.notice.set(msg.delivery === 'Sent'
          ? { kind: 'ok', text: 'Message delivered.' }
          : { kind: 'warn', text: 'Delivery failed. The message is saved on the claim, so you can retry it.' });
        if (clearForm) { this.repairer = ''; this.messageText = ''; }
        this.busy.set(false);
        this.sending.set(false);
      },
      error: err => {
        this.error.set(errorMessage(err));
        this.busy.set(false);
        this.sending.set(false);
      }
    });
  }

  /** Shared wrapper: busy state, error banner and success notice for every write action. */
  private run(op: Observable<ClaimDetail>, okText: string, onDone?: () => void) {
    this.busy.set(true);
    this.error.set('');
    this.notice.set(null);
    op.subscribe({
      next: c => {
        this.claim.set(c);
        this.notice.set({ kind: 'ok', text: okText });
        this.busy.set(false);
        onDone?.();
      },
      error: err => {
        this.error.set(errorMessage(err));
        this.busy.set(false);
      }
    });
  }
}