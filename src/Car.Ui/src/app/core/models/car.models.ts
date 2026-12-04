export interface User {
  id: string;
  displayName: string;
  roles: string[];
}
export interface Person extends User {
  username: string;
}
export interface Car {
  id: string;
  number: string;
  title: string;
  description: string;
  source: string;
  severity: string;
  plant: string;
  line: string | null;
  partNumber: string | null;
  initiatorId: string;
  ownerId: string | null;
  approverId: string | null;
  dueDate: string | null;
  status: string;
  rowVersion: string;
  containmentAction: string | null;
  rootCause: string | null;
  correctiveActionPlan: string | null;
  verificationNotes: string | null;
  cancellationComment: string | null;
  createdAtUtc: string;
  closedAtUtc: string | null;
  allowedActions: string[];
  canEditDraft: boolean;
  canWork: boolean;
  canUpload: boolean;
  canReassign: boolean;
}
export interface Evidence {
  id: string;
  originalName: string;
  contentType: string;
  sizeBytes: number;
  sha256: string;
  uploadedBy: string;
  uploadedAtUtc: string;
  canRemove: boolean;
}
export interface History {
  id: string;
  actorId: string;
  occurredAtUtc: string;
  action: string;
  fieldName?: string;
  fromStatus?: string | null;
  toStatus?: string | null;
  oldValue: string | null;
  newValue: string | null;
  comment: string | null;
}
