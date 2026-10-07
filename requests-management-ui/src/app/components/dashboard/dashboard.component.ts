import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';

import { DashboardService } from '../../services/dashboard.service';
import { RequestStatus, RequestStatusNames } from '../../models/request.model';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [
    CommonModule,
    MatCardModule,
    MatProgressSpinnerModule,
    MatIconModule,
    MatListModule
  ],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss'
})
export class DashboardComponent implements OnInit {
  private dashboardService = inject(DashboardService);

  // אובייקטים להחזקת הנתונים המסכמים מהשרת
  statusSummaries: any[] = [];
  assigneeSummaries: any[] = [];
  
  totalRequests = 0;
  isLoading = false;

  ngOnInit(): void {
    this.loadDashboardData();
  }

  loadDashboardData(): void {
    this.isLoading = true;
    this.dashboardService.getSummary().subscribe({
      next: (res: any) => {
        this.statusSummaries = res.statusSummaries || [];
        this.assigneeSummaries = res.assigneeSummaries || [];
        
        // חישוב סך כל הפניות הקיים במערכת (סכימת המונים)
        this.totalRequests = this.statusSummaries.reduce((sum, item) => sum + item.count, 0);
        this.isLoading = false;
      },
      error: (err) => {
        console.error('שגיאה בטעינת נתוני הדשבורד:', err);
        this.isLoading = false;
      }
    });
  }

  // פונקציות עזר ויזואליות עבור הסטטוסים
  getStatusLabel(status: RequestStatus | number): string {
    return RequestStatusNames[status as RequestStatus] || 'לא ידוע';
  }

  getStatusColor(status: RequestStatus | number): string {
    switch (status) {
      case RequestStatus.New: return '#0288d1'; 
      case RequestStatus.InProgress: return '#1976d2'; 
      case RequestStatus.Waiting: return '#ed6c02'; 
      case RequestStatus.Completed: return '#2e7d32'; 
      default: return '#757575';
    }
  }

  getStatusIcon(status: RequestStatus | number): string {
    switch (status) {
      case RequestStatus.New: return 'fiber_new';
      case RequestStatus.InProgress: return 'trending_flat';
      case RequestStatus.Waiting: return 'hourglass_empty';
      case RequestStatus.Completed: return 'check_circle';
      default: return 'help_outline';
    }
  }
}
