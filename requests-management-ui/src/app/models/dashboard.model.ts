import { RequestStatus } from './request.model';

export interface StatusSummary {
  status: RequestStatus;
  count: number;
}

export interface AssigneeSummary {
  assignedTo: string;
  count: number;
}

export interface DashboardSummary {
  statusSummaries: StatusSummary[];
  assigneeSummaries: AssigneeSummary[];
}
