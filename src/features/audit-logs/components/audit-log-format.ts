import { auditLogsContent as copy } from "../content/auditLogs.content";
import { utcDateTime } from "../schemas/audit-logs.schemas";

const utcFormat = new Intl.DateTimeFormat("en-GB", {
  day: "2-digit",
  month: "short",
  year: "numeric",
  hour: "2-digit",
  minute: "2-digit",
  second: "2-digit",
  timeZone: "UTC",
});

export function formatAuditTime(timestamp: string) {
  return utcFormat.format(new Date(utcDateTime(timestamp)));
}

export function formatAuditCode(value: string) {
  return value.replace(/([a-z\d])([A-Z])/g, "$1 $2").replace(/_/g, " ");
}

export function securityEventLabel(event: string) {
  return (
    copy.filters.eventTypes.find((item) => item.value === event)?.label ?? formatAuditCode(event)
  );
}
