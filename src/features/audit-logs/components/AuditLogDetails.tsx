import { useEffect, useRef, useState, type ReactNode } from "react";
import { auditLogsContent as copy } from "../content/auditLogs.content";
import { loadActivityDetail } from "../hooks/audit-log-data";
import { useAuditRequest } from "../hooks/useAuditRequest";
import type {
  AdminAuditLogDetailRequest,
  SecurityAuditLogListItemDto,
} from "../types/audit-logs.types";
import { formatAuditCode, formatAuditTime, securityEventLabel } from "./audit-log-format";

export type SelectedAuditLog =
  | { category: "security"; item: SecurityAuditLogListItemDto }
  | { category: "activity"; id: number; action: string };

interface Field {
  label: string;
  value: string | number | null;
}

function DetailFields({ fields }: { fields: readonly Field[] }) {
  return (
    <dl className="audit-detail-fields">
      {fields.map(({ label, value }) => (
        <div key={label}>
          <dt>{label}</dt>
          <dd>
            <bdi>{value || copy.detail.missingValue}</bdi>
          </dd>
        </div>
      ))}
    </dl>
  );
}

function ActivityDetails({ id }: { id: number }) {
  const [request] = useState<AdminAuditLogDetailRequest>({ id });
  // [BACKEND-API] GET /api/Admin/AuditLogs/{id}. AdminAuditLogDetailRequest → AdminAuditLogItemDto.
  const { state, refresh } = useAuditRequest(loadActivityDetail, request);

  if (state.status === "loading") return <p role="status">{copy.states.loading}</p>;
  if (state.status === "missing") return <p role="status">{copy.states.detailMissing}</p>;
  if (state.status !== "success") {
    return (
      <div className="audit-state">
        <p role="alert">
          {state.status === "forbidden" ? copy.states.forbidden : copy.states.error}
        </p>
        <button type="button" onClick={refresh}>
          {copy.states.retry}
        </button>
      </div>
    );
  }

  const item = state.data;
  return (
    <DetailFields
      fields={[
        { label: copy.detail.id, value: item.id },
        { label: copy.table.timestamp, value: formatAuditTime(item.createdAt) },
        { label: copy.filters.action, value: formatAuditCode(item.action) },
        { label: copy.table.actor, value: item.actorName },
        { label: copy.detail.actorId, value: item.userId },
        {
          label: copy.filters.entityType,
          value: item.entityType && formatAuditCode(item.entityType),
        },
        { label: copy.filters.entityId, value: item.entityId },
        { label: copy.detail.description, value: item.description },
      ]}
    />
  );
}

function SecurityDetails({ item }: { item: SecurityAuditLogListItemDto }) {
  return (
    <DetailFields
      fields={[
        { label: copy.detail.id, value: item.id },
        { label: copy.table.timestamp, value: formatAuditTime(item.createdAtUtc) },
        { label: copy.filters.eventType, value: securityEventLabel(item.eventType) },
        { label: copy.filters.outcome, value: item.outcome },
        { label: copy.detail.actorId, value: item.actorUserId },
        { label: copy.detail.targetId, value: item.targetUserId },
        { label: copy.detail.maskedIdentifier, value: item.maskedIdentifier },
        { label: copy.filters.provider, value: item.provider },
        { label: copy.detail.reason, value: item.reasonCode },
        { label: copy.detail.ipAddress, value: item.ipAddress },
        { label: copy.detail.resourceType, value: item.resourceType },
        { label: copy.detail.resourceId, value: item.resourceId },
      ]}
    />
  );
}

function RecordDialog({
  title,
  children,
  onClose,
}: {
  title: string;
  children: ReactNode;
  onClose: () => void;
}) {
  const dialog = useRef<HTMLDialogElement>(null);
  useEffect(() => {
    const element = dialog.current;
    if (element && !element.open) element.showModal();
  }, []);

  return (
    <dialog
      ref={dialog}
      className="audit-dialog"
      aria-labelledby="audit-detail-title"
      onClose={onClose}
      data-backdrop-close
    >
      <header>
        <div>
          <p>{copy.detail.title}</p>
          <h2 id="audit-detail-title">{title}</h2>
        </div>
        <button
          type="button"
          aria-label={copy.detail.close}
          onClick={() => dialog.current?.close()}
        >
          <copy.icons.close aria-hidden="true" size={20} />
        </button>
      </header>
      <div className="audit-dialog-body">{children}</div>
    </dialog>
  );
}

export function AuditLogDetails({
  selection,
  onClose,
}: {
  selection: SelectedAuditLog;
  onClose: () => void;
}) {
  if (selection.category === "security") {
    return (
      <RecordDialog title={securityEventLabel(selection.item.eventType)} onClose={onClose}>
        <SecurityDetails item={selection.item} />
      </RecordDialog>
    );
  }
  return (
    <RecordDialog title={formatAuditCode(selection.action)} onClose={onClose}>
      <ActivityDetails id={selection.id} />
    </RecordDialog>
  );
}
