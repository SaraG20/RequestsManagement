import { Component, OnInit, OnDestroy, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule, FormControl } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatInputModule } from '@angular/material/input';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatCardModule } from '@angular/material/card';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';

import { Subject } from 'rxjs';
import { debounceTime, distinctUntilChanged, takeUntil } from 'rxjs/operators';
import { RequestService } from '../../services/request.service';
import { RequestItem, RequestStatus, RequestStatusNames } from '../../models/request.model';
import { RequestDetailDialogComponent } from '../request-detail-dialog/request-detail-dialog.component';

@Component({
  selector: 'app-request-table',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    MatTableModule,
    MatPaginatorModule,
    MatInputModule,
    MatFormFieldModule,
    MatProgressSpinnerModule,
    MatDialogModule,
    MatCardModule,
    MatSelectModule,
    MatButtonModule
  ],
  templateUrl: './request-table.component.html',
  styleUrl: './request-table.component.scss'
})
export class RequestTableComponent implements OnInit, OnDestroy {
  private requestService = inject(RequestService);
  private dialog = inject(MatDialog);

  displayedColumns: string[] = ['id', 'title', 'organizationName', 'priority', 'status', 'createdAt', 'actions'];
  dataSource: RequestItem[] = [];
  
  totalCount = 0;
  pageSize = 10;
  pageIndex = 0;
  isLoading = false;

  RequestStatus = RequestStatus;

  // שדות סינון וחיפוש
  selectedStatus: RequestStatus | undefined = undefined;
  selectedPriority: number | undefined = undefined;
  fromDate: string = '';
  toDate: string = '';
  searchTerm: string = '';

  // שדות מיון - מותאמים לערכי ברירת המחדל של ה-DTO בשרת
  sortBy: string = 'CreatedAt';
  isDescending: boolean = true;

  searchControl = new FormControl('');
  private destroy$ = new Subject<void>();

  ngOnInit(): void {
    this.loadRequests();

    this.searchControl.valueChanges.pipe(
      debounceTime(300),
      distinctUntilChanged(),
      takeUntil(this.destroy$)
    ).subscribe((val) => {
      this.searchTerm = val || '';
      this.pageIndex = 0;
      this.loadRequests();
    });
  }

  loadRequests(): void {
    this.isLoading = true;

    const filterOptions = {
      searchTerm: this.searchTerm,
      status: this.selectedStatus,
      priority: this.selectedPriority,
      fromDate: this.fromDate,
      toDate: this.toDate,
      sortBy: this.sortBy,
      isDescending: this.isDescending
    };

    this.requestService.getRequests(this.pageIndex + 1, this.pageSize, filterOptions)
      .subscribe({
        // הגדרת סוג הנתונים של ה-result וה-err כמו any
        next: (result: any) => {
          this.dataSource = result.items;
          this.totalCount = result.totalCount;
          this.isLoading = false;
        },
        error: (err: any) => {
          console.error('Error fetching requests', err);
          this.isLoading = false;
        }
      });
  }


  onSearchInput(): void {
    this.pageIndex = 0;
    this.loadRequests();
  }

  onStatusChange(): void {
    this.pageIndex = 0;
    this.loadRequests();
  }

  onPriorityChange(): void {
    this.pageIndex = 0;
    this.loadRequests();
  }

  onDateChange(): void {
    this.pageIndex = 0;
    this.loadRequests();
  }

  // פונקציית מיון המופעלת בלחיצה על כותרות העמודות ב-HTML
  onSortChange(column: string): void {
    if (this.sortBy.toLowerCase() === column.toLowerCase()) {
      //הפיכה של כיוון המיון
      this.isDescending = !this.isDescending;
    } else {
      // אם לחצו על עמודה חדשה - הופכים אותה לעמודה הממיינת ומגדירים כיוון יורד כברירת מחדל
      this.sortBy = column;
      this.isDescending = true;
    }
    this.pageIndex = 0;
    this.loadRequests();
  }

  onPageChange(event: PageEvent): void {
    this.pageIndex = event.pageIndex;
    this.pageSize = event.pageSize;
    this.loadRequests();
  }

  openDetailDialog(request: RequestItem): void {
    const dialogRef = this.dialog.open(RequestDetailDialogComponent, {
      width: '550px',
      data: request,
      direction: 'rtl'
    });

    dialogRef.afterClosed().subscribe((result) => {
      if (result) {
        this.loadRequests();
      }
    });
  }

  openDetailsDialog(request: RequestItem): void {
    this.openDetailDialog(request);
  }

  getStatusLabel(status: RequestStatus | number): string {
    return RequestStatusNames[status as RequestStatus] || 'לא ידוע';
  }

  getStatusColor(status: RequestStatus | number): string {
    switch (status) {
      case RequestStatus.New:
        return '#0288d1'; 
      case RequestStatus.InProgress:
        return '#1976d2'; 
      case RequestStatus.Waiting:
        return '#ed6c02'; 
      case RequestStatus.Completed:
        return '#2e7d32'; 
      default: 
        return '#757575';
    }
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
