import { useRecordReturn } from "@/components/layout/useRecordReturn";
import { RecordLink as Link } from "@/components/layout/RecordLink";
import { useParams, useSearchParams } from "react-router-dom";
import { WorkspaceHeading } from "@/components/layout/WorkspaceHeading";
import { connected } from "@/lib/api/api-client";
import { projectDetailContent as c } from "../content/projectDetail.content";
import { projectsContent as common } from "../content/projects.content";
import { useAssigned, supervisorName, reviewed } from "../hooks/useAssigned";
import { validId } from "../schemas/projects.schema";
export function ProjectDetailPage() {
  const { origin } = useRecordReturn();
  const { projectId = "" } = useParams();
  const id = /^[1-9][0-9]*$/.test(projectId) ? Number(projectId) : 0;
  const [params] = useSearchParams();
  const { data, error, retry } = useAssigned(params, id);
  const p = data?.items.find((item) => item.projectId === id);
  return (
    <section className="academic-workspace admin-record">
      <WorkspaceHeading
        title={p?.title ?? c.title}
        description={p?.description ?? ""}
        parent={{
          label: origin?.startsWith("/admin/submissions") ? c.files : c.back,
          route: "/admin/projects" + (params.size ? "?" + params : ""),
        }}
        preview={!connected}
      />
      {error ? (
        <div role="alert">
          {error} <button onClick={retry}>{common.retry}</button>
        </div>
      ) : !p ? (
        <p role="status">{data || !validId(id) ? c.notFound : common.loading}</p>
      ) : (
        <div className="record-grid">
          <section className="record-panel">
            <h2>{c.members}</h2>
            {!p.team.members.length && <p>{c.empty}</p>}
            {p.team.members.map((m) => (
              <div className="record-row" key={m.userId}>
                <Link to={"/admin/students?detail=" + encodeURIComponent(m.userId)}>
                  {m.fullName.trim() || [m.firstName, m.lastName].join(" ").trim() || m.userId}
                </Link>
                <span>{m.roleLabel || (m.isLeader ? common.lead : common.member)}</span>
              </div>
            ))}
          </section>
          <section className="record-panel">
            <h2>{c.supervisor}</h2>
            <Link to={"/admin/supervisors?detail=" + p.supervisor.supervisorId}>
              {supervisorName(p)}
            </Link>
            {[
              [c.team, p.team.name],
              [c.code, p.team.teamCode],
              [c.capacity, p.team.memberCount + " / " + p.team.maxMembers],
              [c.review, reviewed(p)],
            ].map(([label, value]) => (
              <div className="record-row" key={label}>
                <span>{label}</span>
                <strong>{value}</strong>
              </div>
            ))}
          </section>
        </div>
      )}
    </section>
  );
}
