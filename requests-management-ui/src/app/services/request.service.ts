import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { RequestPagedResult, RequestStatus } from '../models/request.model';
import { RequestStatusHistory } from '../models/audit-log.model';

@Injectable({
  providedIn: 'root'
})

export class RequestService {
  private http = inject(HttpClient);
  private apiUrl = 'https://localhost:7078/api/Requests';
  
  getRequests(
    page: number, 
    pageSize: number, 
    filters: {
      searchTerm?: string; 
      status?: number; 
      priority?: number; 
      organizationName?: string;
      assignedTo?: string; 
      fromDate?: string; 
      toDate?: string;
      sortBy?: string;
      isDescending?: boolean;
    } = {}
  ): Observable<RequestPagedResult> {
    
    let params = new HttpParams()
      .set('pageNumber', page.toString())
      .set('pageSize', pageSize.toString())
      .set('sortBy', filters.sortBy || 'CreatedAt')
      .set('isDescending', (filters.isDescending ?? true).toString());

    if (filters.searchTerm) params = params.set('searchTerm', filters.searchTerm);
    if (filters.status !== undefined && filters.status !== null) params = params.set('status', filters.status.toString());
    if (filters.priority !== undefined && filters.priority !== null) params = params.set('priority', filters.priority.toString());
    if (filters.organizationName) params = params.set('organizationName', filters.organizationName);
    if (filters.assignedTo) params = params.set('assignedTo', filters.assignedTo);
    if (filters.fromDate) params = params.set('fromDate', filters.fromDate);
    if (filters.toDate) params = params.set('toDate', filters.toDate);

    return this.http.get<RequestPagedResult>(this.apiUrl, { params });
  }

  updateStatus(id: number, status: RequestStatus, version: string): Observable<any> {
    return this.http.put<any>(`${this.apiUrl}/${id}/status`, { newStatus: status, version });
  }

  getRequestHistory(id: number): Observable<RequestStatusHistory[]> {
    return this.http.get<RequestStatusHistory[]>(`${this.apiUrl}/${id}/history`);
  }
}
