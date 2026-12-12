import { HttpErrorResponse } from '@angular/common/http';
import { errorMessage } from './claims.service';

describe('errorMessage', () => {
  it('explains a network failure', () => {
    expect(errorMessage(new HttpErrorResponse({ status: 0 }))).toContain('Cannot reach the server');
  });

  it('explains a stale-data conflict', () => {
    expect(errorMessage(new HttpErrorResponse({ status: 409 }))).toContain('Someone else');
  });

  it('shows the server detail for a business-rule error', () => {
    const err = new HttpErrorResponse({
      status: 400,
      error: { detail: 'Attach at least one supporting document before approving.' }
    });
    expect(errorMessage(err)).toBe('Attach at least one supporting document before approving.');
  });

  it('falls back to the status code', () => {
    expect(errorMessage(new HttpErrorResponse({ status: 500 }))).toBe('Request failed (500).');
  });
});