import { RecordLink as Link } from "@/components/layout/RecordLink";
import { useOverview } from "../hooks/overview";

import { useId, type CSSProperties, type ReactNode } from "react";
import { dashboardContent as copy } from "../content/dashboard.content";

const dateFormatter = new Intl.DateTimeFormat("en", { dateStyle: "medium", timeZone: "UTC" });
export function DashboardDate({ value }: { value: string | null }) {
  const date = value ? new Date(value) : null;
  if (!date || Number.isNaN(date.getTime())) return copy.missingField;
  return <time dateTime={date.toISOString()}>{dateFormatter.format(date)}</time>;
}

export function DashboardPanel({
  title,
  description,
  link,
  children,
}: {
  title: string;
  description: string;
  link?: { route: string; label: string };
  children: ReactNode;
}) {
  const id = useId();
  return (
    <section className="dashboard-panel" aria-labelledby={id}>
      <header className="dashboard-panel-heading">
        <div>
          <h2 id={id}>{title}</h2>
          <p>{description}</p>
        </div>
        {link && (
          <Link to={link.route}>
            {link.label}
            <copy.icons.external size={14} aria-hidden="true" />
          </Link>
        )}
      </header>
      {children}
    </section>
  );
}

export function AllocationList() {
  const result = useOverview().supervisors;
  if (!result || result === "failed" || !result.faculty) return null;
  const rows = result.faculty
    .filter((s) => s.isActive)
    .sort((a, b) => b.availableCapacity - a.availableCapacity);
  const capacity = rows.reduce((sum, row) => sum + row.maxProjects, 0);
  const assigned = rows.reduce((sum, row) => sum + row.assignedProjectsCount, 0);
  const available = rows.reduce((sum, row) => sum + row.availableCapacity, 0);
  const complete = result.faculty.length === result.totalCount;
  return (
    <DashboardPanel
      {...copy.allocation}
      description={
        complete
          ? copy.allocation.description
          : copy.allocation.description +
            " · " +
            copy.partial(result.faculty.length, result.totalCount)
      }
      link={{ route: copy.allocation.route, label: copy.allocation.link }}
    >
      {!rows.length ? (
        <p role="status">{copy.allocation.empty}</p>
      ) : (
        <>
          <div className="slot-summary">
            <span
              aria-hidden="true"
              style={
                { "--filled": (capacity ? (assigned / capacity) * 100 : 0) + "%" } as CSSProperties
              }
            />
            {copy.slots(assigned, capacity, available)}
          </div>
          <ul className="faculty-rows">
            {rows.map((row) => {
              const name =
                [row.firstName, row.lastName].join(" ").trim() ||
                row.email ||
                String(row.supervisorId);
              return (
                <li key={row.supervisorId}>
                  <Link to={copy.allocation.route + "?detail=" + row.supervisorId}>
                    <span className="faculty-initials" aria-hidden="true">
                      {row.firstName.slice(0, 1)}
                      {row.lastName.slice(0, 1)}
                    </span>
                    <span>
                      <strong>{name}</strong>
                      <small>{row.department}</small>
                    </span>
                    <span className="faculty-load" data-free={row.availableCapacity > 0}>
                      <strong>
                        <span className="academic-sr-only">{copy.allocation.assigned}</span>
                        {row.assignedProjectsCount} / {row.maxProjects}
                      </strong>
                      <small>
                        {row.availableCapacity} {copy.allocation.available}
                      </small>
                    </span>
                  </Link>
                </li>
              );
            })}
          </ul>
        </>
      )}
    </DashboardPanel>
  );
}
export function QueueList({ queue }: { queue: "proposals" | "assignments" }) {
  const result = useOverview()[queue];
  if (!result || result === "failed") return null;
  const config = queue === "proposals" ? copy.approvals : copy.awaiting;
  const items =
    queue === "proposals"
      ? result.pending?.map((row) => ({ ...row, date: row.submittedAt }))
      : result.awaiting?.map((row) => ({ ...row, date: row.reviewedAt }));
  if (!items) return null;
  const rows = items.slice(0, 5);
  return (
    <DashboardPanel
      {...config}
      description={
        result.totalCount > rows.length
          ? copy.partial(rows.length, result.totalCount)
          : config.description
      }
    >
      {!rows.length ? (
        <p role="status">{config.empty}</p>
      ) : (
        <ul className="review-rows">
          {rows.map((row) => (
            <li key={row.projectId}>
              <Link
                to={
                  copy.work.queues[queue].route +
                  (queue === "proposals"
                    ? "?detail=" + row.projectId
                    : "?search=" + encodeURIComponent(row.title))
                }
              >
                <span>
                  <strong>{row.title}</strong>
                  <small>
                    {row.team.name} · {row.team.teamCode}
                  </small>
                </span>
                <DashboardDate value={row.date} />
                <copy.icons.external size={16} aria-hidden="true" />
              </Link>
            </li>
          ))}
        </ul>
      )}
    </DashboardPanel>
  );
}
