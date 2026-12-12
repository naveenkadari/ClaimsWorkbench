import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  ClaimDetail, ClaimStatus, ClaimSummary, CreateClaimRequest,
  Exposure, Policy, RepairerMessage
} from './models';

export const API_URL = 'http://localhost:5080/api';

/** Turns any HTTP failure into one readable sentence for the user. */
export function errorMessage(err: unknown): string {
  if (err instanceof HttpErrorResponse) {
    if (err.status === 0) return 'Cannot reach the server. Is the API running?';
    if (err.status === 409) return 'Someone else changed this claim. Reload it and try again.';
    // ASP.NET ProblemDetails: { title, detail, status }
    return err.error?.detail ?? err.error?.title ?? `Request failed (${err.status}).`;
  }
  return 'Something went wrong.';
}

@Injectable({ providedIn: 'root' })
export class ClaimsService {
  private http = inject(HttpClient);

  list(status?: ClaimStatus | '', adjuster?: string): Observable<ClaimSummary[]> {
    let params = new HttpParams();
    if (status) params = params.set('status', status);
    if (adjuster) params = params.set('adjuster', adjuster);
    return this.http.get<ClaimSummary[]>(`${API_URL}/claims`, { params });
  }

  get(claimNumber: string): Observable<ClaimDetail> {
    return this.http.get<ClaimDetail>(`${API_URL}/claims/${claimNumber}`);
  }

  create(request: CreateClaimRequest): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`${API_URL}/claims`, request);
  }

  changeStatus(claimNumber: string, newStatus: ClaimStatus): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`${API_URL}/claims/${claimNumber}/status`, { newStatus });
  }

  addDocument(claimNumber: string, fileName: string, description: string): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`${API_URL}/claims/${claimNumber}/documents`, { fileName, description });
  }

  recordPayment(claimNumber: string, amount: number): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`${API_URL}/claims/${claimNumber}/payments`, { amount });
  }

  sendMessage(claimNumber: string, repairer: string, text: string): Observable<RepairerMessage> {
    return this.http.post<RepairerMessage>(`${API_URL}/claims/${claimNumber}/messages`, { repairer, text });
  }

  exposure(): Observable<Exposure> {
    return this.http.get<Exposure>(`${API_URL}/exposure`);
  }

  policies(): Observable<Policy[]> {
    return this.http.get<Policy[]>(`${API_URL}/policies`);
  }
}