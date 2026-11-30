import { apiRequest } from "@/lib/api/api-client";
import {
  isAdminAuditLogActions,
  isAdminAuditLogItem,
  isAdminAuditLogList,
  isSecurityAuditLogList,
} from "../schemas/audit-logs.schemas";
import type {
  AdminAuditLogActionsDto,
  AdminAuditLogDetailRequest,
  AdminAuditLogItemDto,
  AdminAuditLogListDto,
  AdminAuditLogQueryDto,
  SecurityAuditLogListDto,
  SecurityAuditLogQueryDto,
} from "../types/audit-logs.types";

const securityPath = "/api/Admin/SecurityAuditLogs";
const activityPath = "/api/Admin/AuditLogs";

function withQuery(path: string, query: SecurityAuditLogQueryDto | AdminAuditLogQueryDto) {
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query)) {
    if (value !== undefined && value !== "") params.set(key, String(value));
  }
  return path + "?" + params.toString();
}

// [BACKEND-API] List Admin security events. GET /api/Admin/SecurityAuditLogs.
// Request: SecurityAuditLogQueryDto; Response: SecurityAuditLogListDto in place of security fixtures.
export function getSecurityAuditLogs(query: SecurityAuditLogQueryDto, signal: AbortSignal) {
  // [BACKEND-API] GET /api/Admin/SecurityAuditLogs. SecurityAuditLogQueryDto → SecurityAuditLogListDto.
  return apiRequest<SecurityAuditLogListDto>(
    withQuery(securityPath, query),
    "GET",
    isSecurityAuditLogList,
    undefined,
    signal,
  );
}

// [BACKEND-API] List Admin activity events. GET /api/Admin/AuditLogs.
// Request: AdminAuditLogQueryDto; Response: AdminAuditLogListDto in place of activity fixtures.
export function getAdminAuditLogs(query: AdminAuditLogQueryDto, signal: AbortSignal) {
  // [BACKEND-API] GET /api/Admin/AuditLogs. AdminAuditLogQueryDto → AdminAuditLogListDto.
  return apiRequest<AdminAuditLogListDto>(
    withQuery(activityPath, query),
    "GET",
    isAdminAuditLogList,
    undefined,
    signal,
  );
}

// [BACKEND-API] Read the action catalog. GET /api/Admin/AuditLogs/actions.
// Request: no parameters or body; Response: AdminAuditLogActionsDto in place of fixture actions.
export function getAdminAuditLogActions(_request: undefined, signal: AbortSignal) {
  // [BACKEND-API] GET /api/Admin/AuditLogs/actions. No request payload → AdminAuditLogActionsDto.
  return apiRequest<AdminAuditLogActionsDto>(
    activityPath + "/actions",
    "GET",
    isAdminAuditLogActions,
    undefined,
    signal,
  );
}

// [BACKEND-API] Retrieve a single activity record. GET /api/Admin/AuditLogs/{id}.
// Request: AdminAuditLogDetailRequest; Response: AdminAuditLogItemDto in place of the fixture record.
export function getAdminAuditLogDetail({ id }: AdminAuditLogDetailRequest, signal: AbortSignal) {
  // [BACKEND-API] GET /api/Admin/AuditLogs/{id}. AdminAuditLogDetailRequest → AdminAuditLogItemDto.
  return apiRequest<AdminAuditLogItemDto>(
    activityPath + "/" + id,
    "GET",
    isAdminAuditLogItem,
    undefined,
    signal,
  );
}
