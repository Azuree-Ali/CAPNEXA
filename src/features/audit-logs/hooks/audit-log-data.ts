import { connected, ApiHttpError } from "@/lib/api/api-client";
import {
  getAdminAuditLogActions,
  getAdminAuditLogDetail,
  getAdminAuditLogs,
  getSecurityAuditLogs,
} from "../api/audit-logs.api";
import { auditLogsContent as copy } from "../content/auditLogs.content";
import { utcDateTime } from "../schemas/audit-logs.schemas";
import type {
  AdminAuditLogDetailRequest,
  AuditListDto,
  AuditPageRequest,
  AuditRequest,
  AuditResponse,
} from "../types/audit-logs.types";

function matchesTime(timestamp: string, { from, to }: AuditPageRequest) {
  const time = Date.parse(utcDateTime(timestamp));
  return (!from || time >= Date.parse(from)) && (!to || time <= Date.parse(to));
}

function paginate<T>(items: readonly T[], { page, pageSize }: AuditPageRequest): AuditListDto<T> {
  const offset = (page - 1) * pageSize;
  return {
    items: items.slice(offset, offset + pageSize),
    page,
    pageSize,
    totalCount: items.length,
    totalPages: Math.ceil(items.length / pageSize),
  };
}

export async function loadAuditList(
  request: AuditRequest,
  signal: AbortSignal,
): Promise<AuditResponse> {
  if (request.category === "security") {
    const { query } = request;
    if (connected) {
      // [BACKEND-API] GET /api/Admin/SecurityAuditLogs. SecurityAuditLogQueryDto → SecurityAuditLogListDto.
      return { category: request.category, data: await getSecurityAuditLogs(query, signal) };
    }
    const items = copy.fixtures.security.filter(
      (item) =>
        (!query.eventType || item.eventType === query.eventType) &&
        (!query.outcome || item.outcome === query.outcome) &&
        (!query.provider || item.provider === query.provider) &&
        (!query.userId ||
          item.actorUserId === query.userId ||
          item.targetUserId === query.userId) &&
        matchesTime(item.createdAtUtc, query),
    );
    return { category: request.category, data: paginate(items, query) };
  }

  const { query } = request;
  if (connected) {
    // [BACKEND-API] GET /api/Admin/AuditLogs. AdminAuditLogQueryDto → AdminAuditLogListDto.
    return { category: request.category, data: await getAdminAuditLogs(query, signal) };
  }
  const items = copy.fixtures.activity.filter(
    (item) =>
      (!query.action || item.action === query.action) &&
      (!query.entityType || item.entityType === query.entityType) &&
      (!query.entityId || item.entityId === query.entityId) &&
      (!query.userId || item.userId === query.userId) &&
      matchesTime(item.createdAt, query),
  );
  return { category: request.category, data: paginate(items, query) };
}

export async function loadAuditActions(request: undefined, signal: AbortSignal) {
  if (connected) {
    // [BACKEND-API] GET /api/Admin/AuditLogs/actions. No request parameters → AdminAuditLogActionsDto.
    return getAdminAuditLogActions(request, signal);
  }
  return copy.fixtures.actions;
}

export async function loadActivityDetail(request: AdminAuditLogDetailRequest, signal: AbortSignal) {
  if (connected) {
    // [BACKEND-API] GET /api/Admin/AuditLogs/{id}. AdminAuditLogDetailRequest → AdminAuditLogItemDto.
    return getAdminAuditLogDetail(request, signal);
  }
  const record = copy.fixtures.activity.find((item) => item.id === request.id);
  if (!record) throw new ApiHttpError(404, "Audit record not found.");
  return record;
}
