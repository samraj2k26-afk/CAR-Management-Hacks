export type CarStatus = 'Draft' | 'Open' | 'Containment' | 'RootCauseAnalysis' | 'CorrectiveAction' | 'Verification' | 'Closed' | 'Cancelled';
export type Severity = 'Low' | 'Medium' | 'High' | 'Critical';
export type CarSource = 'InternalAudit' | 'CustomerComplaint' | 'ProductionNonconformance' | 'Supplier';
export type CarAction = 'Open' | 'StartContainment' | 'ToRootCause' | 'ToCorrectiveAction' | 'ToVerification' | 'Close' | 'Reject' | 'Cancel';

export const STATUSES: CarStatus[] = ['Draft', 'Open', 'Containment', 'RootCauseAnalysis', 'CorrectiveAction', 'Verification', 'Closed', 'Cancelled'];
export const RAIL: CarStatus[] = ['Draft', 'Open', 'Containment', 'RootCauseAnalysis', 'CorrectiveAction', 'Verification', 'Closed'];
export const SEVERITIES: Severity[] = ['Low', 'Medium', 'High', 'Critical'];
export const SOURCES: CarSource[] = ['InternalAudit', 'CustomerComplaint', 'ProductionNonconformance', 'Supplier'];

export const STATUS_LABEL: Record<CarStatus, string> = {
  Draft: 'Draft', Open: 'Open', Containment: 'Containment', RootCauseAnalysis: 'Root cause analysis',
  CorrectiveAction: 'Corrective action', Verification: 'Verification', Closed: 'Closed', Cancelled: 'Cancelled'
};
export const SOURCE_LABEL: Record<CarSource, string> = {
  InternalAudit: 'Internal audit', CustomerComplaint: 'Customer complaint', ProductionNonconformance: 'Production nonconformance', Supplier: 'Supplier'
};
export const ACTION_LABEL: Record<CarAction, string> = {
  Open: 'Open CAR', StartContainment: 'Start containment', ToRootCause: 'Move to root cause analysis',
  ToCorrectiveAction: 'Move to corrective action', ToVerification: 'Send to verification', Close: 'Close CAR',
  Reject: 'Reject and send back', Cancel: 'Cancel CAR'
};
export const FIELD_LABEL: Record<string, string> = {
  Title: 'Title', Description: 'Description', Source: 'Source', Severity: 'Severity', Plant: 'Plant', Line: 'Line',
  PartNumber: 'Part number', Owner: 'Owner', Approver: 'Approver', DueDate: 'Due date',
  ContainmentAction: 'Containment action', RootCause: 'Root cause', CorrectiveActionPlan: 'Corrective action plan',
  VerificationNotes: 'Verification notes', Comment: 'Comment'
};
export const label = (f: string) => FIELD_LABEL[f] ?? f;

export interface Me { id: string; userName: string; displayName: string; roles: string[]; effectiveRole: 'None' | 'Initiator' | 'Owner' | 'Approver'; }
export interface LoginResponse { token: string; expiresAt: string; user: Me; }
export interface Person { id: string; displayName: string; roles: string[]; }

export interface CarListItem {
  id: string; number: string; title: string; status: CarStatus; severity: Severity; plant: string;
  ownerName: string | null; dueDate: string | null; createdAt: string; isOverdue: boolean;
}
export interface Paged<T> { items: T[]; total: number; page: number; pageSize: number; }
export interface ActionInfo { action: CarAction; requiresComment: boolean; missing: string[]; }
export interface HistoryItem {
  id: string; at: string; userName: string; kind: string; field: string | null; oldValue: string | null; newValue: string | null;
  fromStatus: string | null; toStatus: string | null; comment: string | null;
}
export interface AttachmentItem { id: string; fileName: string; sizeBytes: number; contentType: string; uploadedByName: string; uploadedAt: string; canRemove: boolean; }

export interface CarDetail {
  id: string; number: string; title: string; description: string; source: CarSource; severity: Severity; plant: string;
  line: string | null; partNumber: string | null; status: CarStatus; initiatorName: string;
  ownerId: string | null; ownerName: string | null; approverId: string | null; approverName: string | null; dueDate: string | null;
  containmentAction: string | null; rootCause: string | null; correctiveActionPlan: string | null; verificationNotes: string | null;
  createdAt: string; closedAt: string | null; isOverdue: boolean; rowVersion: string;
  allowedActions: ActionInfo[]; editableFields: string[]; canAddAttachment: boolean; canComment: boolean; canReassign: boolean;
  history: HistoryItem[]; attachments: AttachmentItem[];
}
export interface Dashboard { total: number; open: number; overdue: number; byStatus: Record<string, number>; bySeverity: Record<string, number>; }

export interface CreateCar {
  title: string; description: string; source: CarSource | ''; severity: Severity | ''; plant: string;
  line: string; partNumber: string; ownerId: string; approverId: string; dueDate: string;
}
