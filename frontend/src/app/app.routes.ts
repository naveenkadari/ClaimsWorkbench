import { Routes } from '@angular/router';
import { ClaimListComponent } from './pages/claim-list.component';
import { ClaimDetailComponent } from './pages/claim-detail.component';
import { ClaimNewComponent } from './pages/claim-new.component';
import { ExposureComponent } from './pages/exposure.component';

export const routes: Routes = [
  { path: '', component: ClaimListComponent },
  { path: 'claims/new', component: ClaimNewComponent },   // must come before claims/:claimNumber
  { path: 'claims/:claimNumber', component: ClaimDetailComponent },
  { path: 'exposure', component: ExposureComponent },
  { path: '**', redirectTo: '' }
];