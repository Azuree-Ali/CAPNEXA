import { RecordLink as Link } from "@/components/layout/RecordLink";
import { useSearchParams } from "react-router-dom";
import { WorkspaceHeading } from "@/components/layout/WorkspaceHeading";
import { WorkspaceMetrics } from "@/components/data-table/WorkspaceMetrics";
import { TableSkeleton } from "@/components/feedback/Skeleton";
import { connected } from "@/lib/api/api-client";
import { projectsContent as c } from "../content/projects.content";
import { useAssigned, supervisorName, reviewed } from "../hooks/useAssigned";
import type { AdminAssignedProjectListItemDto } from "../types/projects.types";
import "./projects.css";

function ProjectTable({
  items,
  search,
}: {
  items: AdminAssignedProjectListItemDto[];
  search: string;
}) {
  return (
    <div
      className="academic-scroll operation-table"
      role="region"
      aria-label={c.title}
      tabIndex={0}
    >
      <table>
        <caption className="academic-sr-only">{c.title}</caption>
        <thead>
          <tr>
            {c.columns.map((col) => (
              <th key={col} scope="col">
                {col}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {items.map((p) => (
            <tr key={p.projectId}>
              <th scope="row">
                <Link to={{ pathname: String(p.projectId), search }}>{p.title}</Link>
              </th>
              <td data-label={c.columns[1]}>
                <span>
                  {p.team.name}
                  <small className="operation-secondary">{p.team.teamCode}</small>
                </span>
              </td>
              <td data-label={c.columns[2]}>{p.team.memberCount}</td>
              <td data-label={c.columns[3]}>
                <Link to={"/admin/supervisors?detail=" + p.supervisor.supervisorId}>
                  {supervisorName(p)}
                </Link>
              </td>
              <td data-label={c.columns[4]}>{reviewed(p)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
export function ProjectsPage() {
  const [params, update] = useSearchParams();
  const { title, teamCode, page, data, error, retry } = useAssigned(params);
  const pending = !data && !error;
  function move(n: number) {
    const next = new URLSearchParams(params);
    next.set("page", String(n));
    update(next);
  }
  return (
    <section className="academic-workspace connected-workspace projects-directory">
      <WorkspaceHeading title={c.title} description={c.description} preview={false}>
        <small className="academic-status" data-connected={connected}>
          {connected ? c.live : c.preview}
        </small>
      </WorkspaceHeading>
      <div className="project-summary">
        <Link to="/admin/dashboard">
          <c.icons.back size={16} aria-hidden="true" />
          {c.overview}
        </Link>
        <div aria-live="polite">
          {data && <WorkspaceMetrics items={[{ label: c.total, value: data.totalCount }]} />}
        </div>
      </div>
      <div className="academic-records academic-result">
        <form
          className="academic-tools operation-tools"
          key={params.toString()}
          onSubmit={(event) => {
            event.preventDefault();
            const fields = new FormData(event.currentTarget);
            const next = new URLSearchParams();
            for (const name of ["title", "teamCode"]) {
              const value = String(fields.get(name) ?? "").trim();
              if (value) next.set(name, value);
            }
            if (next.toString() === params.toString()) retry();
            else update(next);
          }}
        >
          <label>
            <span>{c.search}</span>
            <input name="title" type="search" defaultValue={title} />
          </label>
          <label>
            <span>{c.code}</span>
            <input name="teamCode" type="search" defaultValue={teamCode} />
          </label>
          <button type="submit" className="project-submit">
            <c.icons.search size={16} aria-hidden="true" />
            {c.submit}
          </button>
          <button type="reset" onClick={() => update({})}>
            {c.reset}
          </button>
          <button type="button" className="operation-refresh" onClick={retry} disabled={pending}>
            <c.icons.refresh size={16} aria-hidden="true" />
            {c.refresh}
          </button>
        </form>
        {error ? (
          <div className="academic-empty">
            <p role="alert">{error}</p>
            <button onClick={retry}>{c.retry}</button>
          </div>
        ) : !data ? (
          <div className="academic-empty is-loading" role="status">
            {c.loading}
            <TableSkeleton />
          </div>
        ) : (
          <>
            {data.items.length ? (
              <ProjectTable items={data.items} search={params.toString()} />
            ) : (
              <div className="academic-empty" role="status">
                {c.empty}
              </div>
            )}
            {(data.totalPages > 0 || page > 1) && (
              <nav className="academic-tools operation-pagination" aria-label={c.navigation}>
                <button disabled={page <= 1} onClick={() => move(page - 1)}>
                  <c.icons.previous size={16} aria-hidden="true" />
                  {c.previous}
                </button>
                {data.totalPages > 0 && (
                  <span aria-live="polite">
                    {c.page} {data.page} / {data.totalPages}
                  </span>
                )}
                <button disabled={page >= data.totalPages} onClick={() => move(page + 1)}>
                  {c.next}
                  <c.icons.next size={16} aria-hidden="true" />
                </button>
              </nav>
            )}
          </>
        )}
      </div>
    </section>
  );
}
