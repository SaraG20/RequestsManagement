import { Component, Inject, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MAT_DIALOG_DATA, MatDialogRef, MatDialogModule } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { MatSelectModule } from '@angular/material/select';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { FormsModule } from '@angular/forms';
import { RequestItem, RequestStatus, RequestStatusNames } from '../../models/request.model';
import { RequestStatusHistory } from '../../models/audit-log.model';
import { RequestService } from '../../services/request.service';

@Component({
  selector: 'app-request-detail-dialog',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    MatDialogModule,
    MatButtonModule,
    MatSelectModule,
    MatFormFieldModule,
    MatProgressSpinnerModule,
    MatSnackBarModule
  ],
  templateUrl: './request-detail-dialog.component.html',
  styleUrl: './request-detail-dialog.component.scss'
})
export class RequestDetailDialogComponent implements OnInit {
  private requestService = inject(RequestService);
  private snackBar = inject(MatSnackBar);
  public dialogRef = inject(MatDialogRef<RequestDetailDialogComponent>);

  selectedStatus: RequestStatus | null = null;
  isSaving = false;
  
  RequestStatus = RequestStatus;

  historyList: RequestStatusHistory[] = [];
  isLoadingHistory = true;

  constructor(@Inject(MAT_DIALOG_DATA) public data: RequestItem) {}

  ngOnInit(): void {
    this.selectedStatus = this.data.status;
    this.loadHistory();
  }

  loadHistory(): void {
    this.isLoadingHistory = true;
    this.requestService.getRequestHistory(this.data.id).subscribe({
      next: (history) => {
        this.historyList = history;
        this.isLoadingHistory = false;
      },
      error: (err) => {
        console.error('Failed to load history', err);
        this.isLoadingHistory = false;
      }
    });
  }

  getStatusLabel(status: RequestStatus | number): string {
    return RequestStatusNames[status as RequestStatus] || 'לא ידוע';
  }

saveStatus(): void {

  if (this.selectedStatus === null || this.selectedStatus === undefined) {
    return;
  }

  // המרה של הערך הנבחר והערך הקיים למספר לצורך השוואה מדויקת
  const statusToSend = Number(this.selectedStatus);
  const currentStatus = Number(this.data.status);

  if (statusToSend === currentStatus) {
    return;
  }

  this.isSaving = true;
  
  // שליחת הסטטוס המומר כמספר לתוך ה-Service
  this.requestService.updateStatus(this.data.id, statusToSend, this.data.version)
    .subscribe({
      next: (res: any) => {
        this.isSaving = false;
        
        // עדכון המודל המקומי בערכים המדויקים שחזרו מהשרת
        this.data.status = Number(res.status);
        this.selectedStatus = Number(res.status); 
        this.data.version = res.version; 
        this.data.updatedAt = res.updatedAt;

        // רענון ההיסטוריה המוצגת במסך
        this.loadHistory();

        this.snackBar.open('הסטטוס עודכן בהצלחה!', 'סגור', {
          duration: 3000,
          horizontalPosition: 'center',
          verticalPosition: 'bottom'
        });
      },
      error: (err) => {
        this.isSaving = false;
        if (err.status === 409) {
          this.snackBar.open('שגיאת התנגשות: הבקשה עודכנה על ידי משתמש אחר. אנא רענן את העמוד.', 'הבנתי', {
            duration: 5000,
            panelClass: ['error-snackbar']
          });
        } else {
          this.snackBar.open('התרחשה שגיאה בעדכון הסטטוס. אנא נסה שנית.', 'סגור', {
            duration: 3000
          });
        }
      }
    });
}

  close(): void {
    this.dialogRef.close(false);
  }
}
