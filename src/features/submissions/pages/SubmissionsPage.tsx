import { useState } from "react";
import { useLocation, useNavigate, useSearchParams } from "react-router-dom";
import { WorkspaceHeading } from "@/components/layout/WorkspaceHeading";
import { RecordLink } from "@/components/layout/RecordLink";
import { supervisorName } from "@/features/projects/hooks/useAssigned";
import { submissionsContent as c } from "../content/submissions.content";
import { useSubmissions, uploaded } from "../hooks/useSubmissions";
import { SubmissionDetail } from "../components/SubmissionDetail";
import type { SubmissionRecord } from "../types/submissions.types";
import "./submissions.css";

const size = 5;
export function SubmissionsPage() {
  const location = useLocation();
  const state: unknown = location.state;
  const listKey =
    state && typeof state === "object" && "listKey" in state && typeof state.listKey === "string"
      ? state.listKey
      : location.key;
  const { result, retry } = useSubmissions();
  return (
    <section className="academic-workspace connected-workspace submission-monitor">
      <WorkspaceHeading title={c.title} description={c.description} />
      {result.status === "ready" ? (
        <Directory key={listKey} listKey={listKey} rows={result.rows} />
      ) : result.status === "loading" ? (
        <p role="status">{c.loading}</p>
      ) : (
        <div role="alert">
          {c.error}
          <button onClick={retry}>{c.retry}</button>
        </div>
      )}
    </section>
  );
}
function Directory({ rows, listKey }: { rows: SubmissionRecord[]; listKey: string }) {
  const navigate = useNavigate();
  const { state }: { state: unknown } = useLocation();
  const modalEntry = Boolean(
    state && typeof state === "object" && "inspecting" in state && state.inspecting,
  );
  const [initial, update] = useSearchParams();
  const [params, setParams] = useState(() => {
    const filters = new URLSearchParams();
    for (const key of ["q", "review", "page"]) {
      const field = initial.get(key);
      if (field) filters.set(key, field);
    }
    return filters;
  });
  function commit(next: URLSearchParams) {
    if (next.has("file")) {
      update(next, {
        replace: modalEntry,
        preventScrollReset: true,
        state: { listKey, inspecting: true },
      });
      return;
    }
    setParams(next);
    update(next, { replace: true, preventScrollReset: true, state: { listKey } });
  }
  const value = (key: string) => params.get(key) ?? "";
  function change(values: Record<string, string>) {
    const next = new URLSearchParams(params);
    if (!("file" in values)) next.delete("page");
    for (const [key, val] of Object.entries(values)) {
      if (val) next.set(key, val);
      else next.delete(key);
    }
    commit(next);
  }
  const query = value("q").trim().toLowerCase();
  const review = value("review");
  const current = rows.filter((r) => r.isLatest);
  const pool = current.filter((r) =>
    [
      r.title,
      r.fileName,
      r.project.title,
      r.project.team.name,
      r.project.team.teamCode,
      supervisorName(r.project),
    ]
      .join(" ")
      .toLowerCase()
      .includes(query),
  );
  const matches = pool.filter((r) => !review || review === c.reviews[r.review]);
  const pages = Math.max(1, Math.ceil(matches.length / size));
  const page = Math.max(1, Math.min(pages, Math.floor(Number(value("page"))) || 1));
  const selected = rows.find((r) => r.submissionId === Number(initial.get("file")));
  const open = (id: number) => change({ file: String(id) });
  const statuses = ["all", "pending", "changes", "reviewed"] as const;
  return (
    <>
      <div className="academic-records submission-list">
        <div className="file-queues" role="group" aria-label={c.review}>
          {statuses.map((key) => {
            const Icon = c.icons[key];
            const status = key === "all" ? "" : c.reviews[key];
            const count = key === "all" ? pool.length : pool.filter((r) => r.review === key).length;
            return (
              <button
                key={key}
                aria-pressed={review === status}
                onClick={() => change({ review: status })}
              >
                <Icon size={17} aria-hidden />
                {status || c.all}
                <strong>{count}</strong>
              </button>
            );
          })}
        </div>
        <div className="file-bar">
          <label>
            <c.icons.search aria-hidden size={18} />
            <input
              type="search"
              aria-label={c.search}
              placeholder={c.placeholder}
              value={value("q")}
              onChange={(e) => change({ q: e.target.value })}
            />
          </label>
          <button
            disabled={!review && !value("q") && page === 1}
            onClick={() => commit(new URLSearchParams())}
          >
            {c.clear}
          </button>
          <strong role="status">{c.results(matches.length)}</strong>
        </div>
        {matches.length ? (
          <table className="file-grid">
            <thead>
              <tr>
                {[c.file, c.project, c.supervisor, c.uploaded, c.review].map((h) => (
                  <th key={h} scope="col">
                    {h}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody key={page}>
              {matches.slice((page - 1) * size, page * size).map((r) => (
                <tr key={r.submissionId}>
                  <th scope="row">
                    <button data-row={r.submissionId} onClick={() => open(r.submissionId)}>
                      <c.icons.file size={19} aria-hidden />
                      <span>
                        <strong>{r.title}</strong>
                        <small>
                          {c.version(r.version)} · {r.fileName.split(".").pop()?.toUpperCase()}
                        </small>
                      </span>
                    </button>
                  </th>
                  <td data-label={c.project}>
                    <RecordLink to={"/admin/projects/" + r.projectId}>
                      {r.project.title}
                      <small>
                        {r.project.team.name} · {r.project.team.teamCode}
                      </small>
                    </RecordLink>
                  </td>
                  <td data-label={c.supervisor}>
                    <RecordLink
                      to={"/admin/supervisors?detail=" + r.project.supervisor.supervisorId}
                    >
                      {supervisorName(r.project)}
                    </RecordLink>
                  </td>
                  <td data-label={c.uploaded}>
                    <span className="submitted-cell">
                      <time dateTime={r.submittedAt}>{uploaded(r.submittedAt)}</time>
                      {r.isLate && <span data-state="late">{c.late}</span>}
                    </span>
                  </td>
                  <td data-label={c.review}>
                    <span data-state={r.review}>{c.reviews[r.review]}</span>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : (
          <p className="academic-empty" role="status">
            {c.empty}
          </p>
        )}
        {matches.length > 0 && (
          <div className="file-pager">
            <button disabled={page === 1} onClick={() => change({ page: String(page - 1) })}>
              <c.icons.previous size={16} aria-hidden />
              {c.previous}
            </button>
            <span aria-live="polite">{c.page(page, pages)}</span>
            <button disabled={page === pages} onClick={() => change({ page: String(page + 1) })}>
              {c.next}
              <c.icons.next size={16} aria-hidden />
            </button>
          </div>
        )}
      </div>
      {selected && (
        <SubmissionDetail
          item={selected}
          rows={rows}
          choose={open}
          close={() => (modalEntry ? navigate(-1) : change({ file: "" }))}
        />
      )}
    </>
  );
}
