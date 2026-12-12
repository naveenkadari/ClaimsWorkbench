import { Routes } from '@angular/router';
import { ClaimListComponent } from './pages/claim-list.component';
import { ClaimDetailComponent } from './pages/claim-detail.component';

export const routes: Routes = [
  { path: '', component: ClaimListComponent },
  { path: 'claims/:claimNumber', component: ClaimDetailComponent },
  { path: '**', redirectTo: '' }
];