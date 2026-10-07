import { RequestStatus } from './request.model';

export interface RequestStatusHistory {
  id: number;
  requestItemId: number;
  oldStatus: RequestStatus;
  newStatus: RequestStatus;
  changedAt: string;
}
