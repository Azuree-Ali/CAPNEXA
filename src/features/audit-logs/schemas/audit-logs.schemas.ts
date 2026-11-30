import { isObject } from "@/lib/api/api-client";
import type {
  AdminAuditLogActionsDto,
  AdminAuditLogItemDto,
  AdminAuditLogListDto,
  AuditListDto,
  SecurityAuditLogListDto,
  SecurityAuditLogListItemDto,
} from "../types/audit-logs.types";

export function utcDateTime(value: string) {
  return /(?:Z|[+-]\d{2}:\d{2})$/i.test(value) ? value : value + "Z";
}

function isTimestamp(value: unknown): value is string {
  return (
    typeof value === "string" &&
    /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|[+-]\d{2}:\d{2})?$/.test(value) &&
    Number.isFinite(Date.parse(utcDateTime(value)))
  );
}

function isInteger(value: unknown, minimum: number): value is number {
  return typeof value === "number" && Number.isSafeInteger(value) && value >= minimum;
}

function nullableStrings(value: Record<string, unknown>, keys: readonly string[]) {
  return keys.every((key) => value[key] === null || typeof value[key] === "string");
}

function isAuditList<T>(
  value: unknown,
  row: (item: unknown) => item is T,
): value is AuditListDto<T> {
  return (
    isObject(value) &&
    isInteger(value.page, 1) &&
    isInteger(value.pageSize, 1) &&
    value.pageSize <= 100 &&
    isInteger(value.totalCount, 0) &&
    isInteger(value.totalPages, 0) &&
    value.totalPages === Math.ceil(value.totalCount / value.pageSize) &&
    Array.isArray(value.items) &&
    value.items.length <= value.pageSize &&
    value.items.every(row)
  );
}

function isSecurityAuditLogItem(value: unknown): value is SecurityAuditLogListItemDto {
  return (
    isObject(value) &&
    isInteger(value.id, 1) &&
    isTimestamp(value.createdAtUtc) &&
    typeof value.eventType === "string" &&
    typeof value.outcome === "string" &&
    nullableStrings(value, [
      "reasonCode",
      "provider",
      "actorUserId",
      "targetUserId",
      "maskedIdentifier",
      "ipAddress",
      "resourceType",
      "resourceId",
    ])
  );
}

export function isSecurityAuditLogList(value: unknown): value is SecurityAuditLogListDto {
  return isAuditList(value, isSecurityAuditLogItem);
}

export function isAdminAuditLogItem(value: unknown): value is AdminAuditLogItemDto {
  return (
    isObject(value) &&
    isInteger(value.id, 1) &&
    isTimestamp(value.createdAt) &&
    typeof value.action === "string" &&
    nullableStrings(value, ["entityType", "entityId", "userId", "actorName", "description"])
  );
}

export function isAdminAuditLogList(value: unknown): value is AdminAuditLogListDto {
  return isAuditList(value, isAdminAuditLogItem);
}

export function isAdminAuditLogActions(value: unknown): value is AdminAuditLogActionsDto {
  return (
    isObject(value) &&
    Array.isArray(value.actions) &&
    value.actions.every(
      (item: unknown) =>
        isObject(item) &&
        typeof item.action === "string" &&
        item.action.length > 0 &&
        typeof item.group === "string" &&
        item.group.length > 0,
    )
  );
}
