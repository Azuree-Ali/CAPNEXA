import { useState, type SubmitEvent } from "react";
import { auditLogsContent as copy } from "../content/auditLogs.content";
import { loadAuditActions } from "../hooks/audit-log-data";
import { useAuditRequest } from "../hooks/useAuditRequest";
import type { AuditCategory, AuditRequest } from "../types/audit-logs.types";
import { formatAuditCode } from "./audit-log-format";

export const defaultPageSize = 20;

function AuditSelect({
  name,
  label,
  items,
}: {
  name: string;
  label: string;
  items: readonly { value: string; label: string }[];
}) {
  return (
    <label>
      {label}
      <select name={name}>
        <option value="">{copy.filters.anyOption}</option>
        {items.map((item) => (
          <option key={item.value} value={item.value}>
            {item.label}
          </option>
        ))}
      </select>
    </label>
  );
}

function ActivityActionFilter() {
  // [BACKEND-API] GET /api/Admin/AuditLogs/actions. No request parameters → AdminAuditLogActionsDto.
  const { state, refresh } = useAuditRequest(loadAuditActions, undefined);
  const actions = state.status === "success" ? state.data.actions : [];
  const groups = [...new Set(actions.map((entry) => entry.group))];
  return (
    <div className="audit-action-field">
      <label>
        {copy.filters.action}
        <select name="action" disabled={!groups.length}>
          <option value="">{copy.filters.anyOption}</option>
          {groups.map((key) => (
            <optgroup
              key={key}
              label={
                Object.hasOwn(copy.filters.actionGroups, key)
                  ? copy.filters.actionGroups[key]
                  : formatAuditCode(key)
              }
            >
              {actions
                .filter((item) => item.group === key)
                .map(({ action }) => (
                  <option key={action} value={action}>
                    {formatAuditCode(action)}
                  </option>
                ))}
            </optgroup>
          ))}
        </select>
      </label>
      {state.status === "loading" && <small role="status">{copy.states.loadingActions}</small>}
      {state.status === "success" && !groups.length && <small>{copy.states.noActions}</small>}
      {["error", "missing", "forbidden"].includes(state.status) && (
        <div className="audit-action-error">
          <small role="status">{copy.states.actionsError}</small>
          <button type="button" onClick={refresh}>
            {copy.states.retry}
          </button>
        </div>
      )}
    </div>
  );
}

interface Props {
  category: AuditCategory;
  onApply: (request: AuditRequest) => void;
  onClear: () => void;
}

export function AuditLogFilters({ category, onApply, onClear }: Props) {
  const [invalidRange, setInvalidRange] = useState(false);

  function submit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();
    const fields = new FormData(event.currentTarget);
    const get = (name: string) => String(fields.get(name) ?? "").trim() || undefined;
    const from = get("from");
    const to = get("to");
    if (from && to && from > to) {
      setInvalidRange(true);
      return;
    }
    setInvalidRange(false);
    const common = {
      page: 1,
      pageSize: Number(get("pageSize") ?? defaultPageSize),
      userId: get("userId"),
      from: from && from + "T00:00:00Z",
      to: to && to + "T23:59:59.9999999Z",
    };
    if (category === "security") {
      onApply({
        category,
        query: {
          ...common,
          eventType: get("eventType"),
          outcome: get("outcome"),
          provider: get("provider"),
        },
      });
    } else {
      onApply({
        category,
        query: {
          ...common,
          action: get("action"),
          entityType: get("entityType"),
          entityId: get("entityId"),
        },
      });
    }
  }

  return (
    <form
      className="audit-filters"
      aria-labelledby="audit-filters-title"
      onSubmit={submit}
      onReset={() => {
        setInvalidRange(false);
        onClear();
      }}
    >
      <h2 id="audit-filters-title">
        <copy.icons.filter aria-hidden="true" size={17} />
        {copy.filters.title}
      </h2>
      <div className="audit-filter-grid">
        {category === "security" ? (
          <>
            <AuditSelect
              name="eventType"
              label={copy.filters.eventType}
              items={copy.filters.eventTypes}
            />
            <AuditSelect
              name="outcome"
              label={copy.filters.outcome}
              items={copy.filters.outcomes}
            />
            <AuditSelect
              name="provider"
              label={copy.filters.provider}
              items={copy.filters.providers}
            />
          </>
        ) : (
          <>
            <ActivityActionFilter />
            <label>
              {copy.filters.entityType}
              <input name="entityType" />
            </label>
            <label>
              {copy.filters.entityId}
              <input name="entityId" dir="auto" />
            </label>
          </>
        )}
        <label>
          {copy.filters.userId}
          <input
            name="userId"
            type="search"
            placeholder={copy.filters.userHint[category]}
            dir="auto"
          />
        </label>
        <label>
          {copy.filters.from}
          <input
            name="from"
            type="date"
            aria-invalid={invalidRange || undefined}
            aria-describedby={invalidRange ? "audit-date-error" : undefined}
          />
        </label>
        <label>
          {copy.filters.to}
          <input
            name="to"
            type="date"
            aria-invalid={invalidRange || undefined}
            aria-describedby={invalidRange ? "audit-date-error" : undefined}
          />
        </label>
        <label>
          {copy.filters.pageSize}
          <select name="pageSize" defaultValue={defaultPageSize}>
            {copy.filters.pageSizes.map((size) => (
              <option key={size}>{size}</option>
            ))}
          </select>
        </label>
        <div className="audit-filter-actions">
          <button type="submit" className="audit-primary">
            {copy.filters.apply}
          </button>
          <button type="reset">{copy.filters.clear}</button>
        </div>
      </div>
      {invalidRange && (
        <p id="audit-date-error" className="audit-error" role="alert">
          {copy.filters.invalidRange}
        </p>
      )}
    </form>
  );
}
