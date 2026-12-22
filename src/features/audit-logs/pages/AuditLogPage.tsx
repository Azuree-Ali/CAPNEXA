import { usePreviousView, useRememberView } from "@/components/layout/workspaceHistory";
import { useRef, useState, type KeyboardEvent } from "react";
import { connected } from "@/lib/api/api-client";
import { WorkspaceHeading } from "@/components/layout/WorkspaceHeading";
import { auditLogsContent as copy } from "../content/auditLogs.content";
import { AuditLogFilters, defaultPageSize } from "../components/AuditLogFilters";
import { AuditLogTable } from "../components/AuditLogTable";
import { AuditLogDetails, type SelectedAuditLog } from "../components/AuditLogDetails";
import { loadAuditList } from "../hooks/audit-log-data";
import { useAuditRequest } from "../hooks/useAuditRequest";
import type { AuditCategory, AuditRequest } from "../types/audit-logs.types";
import "./audit-logs.css";

const categories: readonly AuditCategory[] = ["security", "activity"];

function defaultRequest(category: AuditCategory): AuditRequest {
  return { category, query: { page: 1, pageSize: defaultPageSize } };
}

function AuditCategoryPanel({
  request,
  setRequest,
}: {
  request: AuditRequest;
  setRequest: (next: AuditRequest) => void;
}) {
  const category = request.category;
  const [reset, clear] = useState(0);
  const [selection, setSelection] = useState<SelectedAuditLog>();
  const recordsHeading = useRef<HTMLHeadingElement>(null);
  // [BACKEND-API] GET /api/Admin/SecurityAuditLogs or GET /api/Admin/AuditLogs.
  // Request: SecurityAuditLogQueryDto or AdminAuditLogQueryDto; Response: SecurityAuditLogListDto or AdminAuditLogListDto.
  const { state, refresh } = useAuditRequest(loadAuditList, request);
  const data = state.status === "success" ? state.data.data : null;
  const filtered = Object.entries(request.query).some(
    ([key, value]) => key !== "page" && key !== "pageSize" && Boolean(value),
  );

  function setPage(page: number) {
    recordsHeading.current?.focus();
    setRequest({ ...request, query: { ...request.query, page } });
  }

  return (
    <div
      role="tabpanel"
      id="audit-category-panel"
      aria-labelledby={"audit-tab-" + category}
      className="audit-panel"
    >
      <p className="audit-hint">{copy.hint[category]}</p>
      <AuditLogFilters
        key={reset}
        initial={request}
        category={category}
        onApply={setRequest}
        onClear={() => {
          clear((n) => n + 1);
          setRequest(defaultRequest(category));
        }}
      />
      <section className="audit-records" aria-labelledby="audit-records-title">
        <header className="audit-records-head">
          <div>
            <h2 tabIndex={-1} ref={recordsHeading} id="audit-records-title">
              {copy.table.title}
            </h2>
            <div className="audit-result-line" aria-live="polite">
              {data && (
                <>
                  <span>{copy.table.results(data.totalCount)}</span>
                  <span>{copy.table.newest}</span>
                </>
              )}
            </div>
          </div>
          <button type="button" onClick={refresh}>
            <copy.icons.refresh aria-hidden="true" size={17} />
            {copy.states.refresh}
          </button>
        </header>
        {state.status === "loading" && (
          <p className="audit-state" role="status">
            {copy.states.loading}
          </p>
        )}
        {(state.status === "missing" ||
          state.status === "forbidden" ||
          state.status === "error") && (
          <div className="audit-state">
            <p role="alert">
              {state.status === "missing"
                ? copy.states.unavailable[category]
                : state.status === "forbidden"
                  ? copy.states.forbidden
                  : copy.states.error}
            </p>
            <button
              type="button"
              onClick={() => {
                recordsHeading.current?.focus();
                refresh();
              }}
            >
              {copy.states.retry}
            </button>
          </div>
        )}
        {state.status === "success" &&
          (state.data.data.items.length ? (
            <AuditLogTable response={state.data} onDetails={setSelection} onPage={setPage} />
          ) : (
            <div className="audit-state" role="status">
              <p>
                {state.data.data.totalCount > 0
                  ? copy.states.outsidePage
                  : filtered
                    ? copy.states.noMatches
                    : copy.states.empty}
              </p>
              {state.data.data.totalCount > 0 && (
                <button type="button" onClick={() => setPage(1)}>
                  {copy.pagination.first}
                </button>
              )}
            </div>
          ))}
      </section>
      {selection && (
        <AuditLogDetails selection={selection} onClose={() => setSelection(undefined)} />
      )}
    </div>
  );
}

export function AuditLogPage() {
  const saved = usePreviousView("audit");
  const [requests, save] = useState<Record<AuditCategory, AuditRequest>>(
    () =>
      saved?.requests ?? {
        security: defaultRequest("security"),
        activity: defaultRequest("activity"),
      },
  );
  const [category, setCategory] = useState<AuditCategory>(saved?.category ?? "security");
  const [focusTab, setFocusTab] = useState<AuditCategory>(saved?.category ?? "security");
  useRememberView("audit", { category, requests });
  const tabList = useRef<HTMLDivElement>(null);

  function moveTab(event: KeyboardEvent<HTMLButtonElement>, current: AuditCategory) {
    if (!["ArrowLeft", "ArrowRight", "Home", "End"].includes(event.key)) return;
    event.preventDefault();
    const next =
      event.key === "Home"
        ? "security"
        : event.key === "End"
          ? "activity"
          : current === "security"
            ? "activity"
            : "security";
    setFocusTab(next);
    tabList.current?.querySelector<HTMLButtonElement>("#audit-tab-" + next)?.focus();
  }

  return (
    <section className="academic-workspace audit-workspace">
      <WorkspaceHeading title={copy.title} description={copy.description} preview={false}>
        {!connected && (
          <p className="audit-preview">
            <copy.icons.success size={15} aria-hidden="true" />
            {copy.preview}
          </p>
        )}
      </WorkspaceHeading>
      <div
        className="audit-tabs"
        role="tablist"
        aria-label={copy.categoryLabel}
        ref={tabList}
        onBlur={(event) => {
          if (!event.currentTarget.contains(event.relatedTarget)) setFocusTab(category);
        }}
      >
        {categories.map((name) => {
          const { icon: Icon, title } = copy.categories[name];
          return (
            <button
              key={name}
              type="button"
              role="tab"
              id={"audit-tab-" + name}
              aria-controls="audit-category-panel"
              aria-selected={category === name}
              tabIndex={focusTab === name ? 0 : -1}
              onClick={() => {
                setCategory(name);
                setFocusTab(name);
              }}
              onKeyDown={(event) => moveTab(event, name)}
            >
              <Icon aria-hidden="true" size={18} />
              {title}
            </button>
          );
        })}
      </div>
      <AuditCategoryPanel
        key={category}
        request={requests[category]}
        setRequest={(next) => save((prev) => ({ ...prev, [category]: next }))}
      />
    </section>
  );
}
