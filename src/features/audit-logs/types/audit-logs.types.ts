export type AuditCategory = "security" | "activity";

export interface AuditPageRequest {
  page: number;
  pageSize: number;
  userId?: string;
  from?: string;
  to?: string;
}

export interface SecurityAuditLogQueryDto extends AuditPageRequest {
  eventType?: string;
  outcome?: string;
  provider?: string;
}

export interface AdminAuditLogQueryDto extends AuditPageRequest {
  action?: string;
  entityType?: string;
  entityId?: string;
}

export interface AdminAuditLogDetailRequest {
  id: number;
}

export interface AuditPageInfo {
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface AuditListDto<T> extends AuditPageInfo {
  items: readonly T[];
}

export interface SecurityAuditLogListItemDto {
  id: number;
  createdAtUtc: string;
  eventType: string;
  outcome: string;
  reasonCode: string | null;
  provider: string | null;
  actorUserId: string | null;
  targetUserId: string | null;
  maskedIdentifier: string | null;
  ipAddress: string | null;
  resourceType: string | null;
  resourceId: string | null;
}

export interface SecurityAuditLogListDto extends Omit<
  AuditListDto<SecurityAuditLogListItemDto>,
  "items"
> {
  items: readonly SecurityAuditLogListItemDto[];
}

export interface AdminAuditLogItemDto {
  id: number;
  action: string;
  entityType: string | null;
  entityId: string | null;
  userId: string | null;
  actorName: string | null;
  description: string | null;
  createdAt: string;
}

export interface AdminAuditLogListDto extends AuditPageInfo {
  items: readonly AdminAuditLogItemDto[];
}

export interface AdminAuditLogActionDto {
  action: string;
  group: string;
}

export interface AdminAuditLogActionsDto {
  actions: readonly AdminAuditLogActionDto[];
}

export interface SecurityAuditRequest {
  category: "security";
  query: SecurityAuditLogQueryDto;
}

export interface ActivityAuditRequest {
  category: "activity";
  query: AdminAuditLogQueryDto;
}

export type AuditRequest = SecurityAuditRequest | ActivityAuditRequest;

export type AuditResponse =
  | { category: "security"; data: SecurityAuditLogListDto }
  | { category: "activity"; data: AdminAuditLogListDto };
