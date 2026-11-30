import type { ReactNode } from "react";
import { auditLogsContent as copy } from "../content/auditLogs.content";
import type { AuditResponse } from "../types/audit-logs.types";
import { formatAuditCode, formatAuditTime, securityEventLabel } from "./audit-log-format";
import { utcDateTime } from "../schemas/audit-logs.schemas";
import type { SelectedAuditLog } from "./AuditLogDetails";

interface TableRow {
  id: number;
  title: string;
  timestamp: string;
  actor: string | null;
  highlights: ReactNode;
  selection: SelectedAuditLog;
}

function tableRows(response: AuditResponse): TableRow[] {
  if (response.category === "security") {
    return response.data.items.map((item) => ({
      id: item.id,
      title: securityEventLabel(item.eventType),
      timestamp: item.createdAtUtc,
      actor: item.actorUserId || item.maskedIdentifier,
      highlights: (
        <span className="audit-outcome" data-outcome={item.outcome}>
          {item.outcome}
        </span>
      ),
      selection: { category: "security", item },
    }));
  }
  return response.data.items.map((item) => ({
    id: item.id,
    title: formatAuditCode(item.action),
    timestamp: item.createdAt,
    actor: item.actorName || item.userId,
    highlights: item.entityType ? (
      <>
        <bdi>{formatAuditCode(item.entityType)}</bdi>
        {item.entityId && (
          <small>
            <bdi>{item.entityId}</bdi>
          </small>
        )}
      </>
    ) : (
      copy.detail.missingValue
    ),
    selection: { category: "activity", id: item.id, action: item.action },
  }));
}

export function AuditLogTable({
  response,
  onDetails,
  onPage,
}: {
  response: AuditResponse;
  onDetails: (selection: SelectedAuditLog) => void;
  onPage: (page: number) => void;
}) {
  const { page, totalPages } = response.data;
  const rows = tableRows(response);
  const categoryLabel = response.category === "security" ? copy.table.outcome : copy.table.entity;
  return (
    <>
      <table className="audit-table" role="table" aria-labelledby="audit-records-title">
        <thead role="rowgroup">
          <tr role="row">
            <th scope="col" role="columnheader">
              {copy.table.event}
            </th>
            <th scope="col" role="columnheader">
              {copy.table.actor}
            </th>
            <th scope="col" role="columnheader">
              {categoryLabel}
            </th>
            <th scope="col" role="columnheader" aria-sort="descending">
              {copy.table.timestamp}
            </th>
            <th scope="col" role="columnheader">
              {copy.table.details}
            </th>
          </tr>
        </thead>
        <tbody role="rowgroup">
          {rows.map((row) => (
            <tr key={row.id} role="row">
              <th scope="row" role="rowheader">
                <bdi>{row.title}</bdi>
              </th>
              <td role="cell">
                <span className="audit-mobile-label" aria-hidden="true">
                  {copy.table.actor}
                </span>
                <bdi>{row.actor || copy.detail.missingValue}</bdi>
              </td>
              <td role="cell">
                <span className="audit-mobile-label" aria-hidden="true">
                  {categoryLabel}
                </span>
                <span>{row.highlights}</span>
              </td>
              <td role="cell">
                <span className="audit-mobile-label" aria-hidden="true">
                  {copy.table.timestamp}
                </span>
                <time dateTime={utcDateTime(row.timestamp)}>{formatAuditTime(row.timestamp)}</time>
              </td>
              <td role="cell">
                <button
                  type="button"
                  aria-label={copy.table.labelDetails(row.title, row.id)}
                  onClick={() => onDetails(row.selection)}
                >
                  {copy.table.details}
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      {totalPages > 1 && <AuditPagination page={page} totalPages={totalPages} onPage={onPage} />}
    </>
  );
}

function AuditPagination({
  page,
  totalPages,
  onPage,
}: {
  page: number;
  totalPages: number;
  onPage: (page: number) => void;
}) {
  return (
    <nav className="audit-pagination" aria-label={copy.pagination.label}>
      <span>{copy.pagination.status(page, totalPages)}</span>
      <button type="button" disabled={page <= 1} onClick={() => onPage(page - 1)}>
        {copy.pagination.previous}
      </button>
      <button type="button" disabled={page >= totalPages} onClick={() => onPage(page + 1)}>
        {copy.pagination.next}
      </button>
    </nav>
  );
}
