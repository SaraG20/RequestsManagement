import { Routes } from '@angular/router';
import { DashboardComponent } from './components/dashboard/dashboard.component';
import { RequestTableComponent } from './components/request-table/request-table.component';

export const routes: Routes = [
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
  { path: 'dashboard', component: DashboardComponent },
  { path: 'requests', component: RequestTableComponent },
  { path: '**', redirectTo: 'dashboard' }
];