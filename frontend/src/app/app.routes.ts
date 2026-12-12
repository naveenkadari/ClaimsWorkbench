import { Routes } from '@angular/router';
import { ClaimListComponent } from './pages/claim-list.component';

export const routes: Routes = [
  { path: '', component: ClaimListComponent },
  { path: '**', redirectTo: '' }
];