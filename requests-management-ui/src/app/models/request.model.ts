export enum RequestStatus {
  New = 0,
  InProgress = 1,
  Waiting = 2,
  Completed = 3
}

export enum RequestPriority {
  Low = 0,
  Medium = 1,
  High = 2
}

export const RequestStatusNames: Record<RequestStatus, string> = {
  [RequestStatus.New]: 'חדש',
  [RequestStatus.InProgress]: 'בטיפול',
  [RequestStatus.Waiting]: 'ממתין',
  [RequestStatus.Completed]: 'הושלם'
};

export interface RequestItem {
  id: number;
  title: string;
  organizationName: string;
  status: RequestStatus;
  priority: RequestPriority;
  assignedTo: string;
  createdAt: string;
  updatedAt: string;
  version: string; // Base64 המחרוזת שמגיעה מה-C#
}

export interface RequestPagedResult {
  items: RequestItem[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}
