import { useRef, type ReactNode } from "react";
import { Link } from "react-router-dom";
import {
  dashboardContent as copy,
  type DashboardQueue,
  type DashboardQueueLink,
} from "../content/dashboard.content";
import { refreshOverview, useOverview } from "../hooks/overview";
function PriorityCard({
  item,
  tone,
  children,
}: {
  item: DashboardQueueLink;
  tone: DashboardQueue | "audit";
  children?: ReactNode;
}) {
  return (
    <article className="dashboard-priority" data-priority={tone}>
      <header>
        <span className="dashboard-priority-icon">
          <item.icon size={20} strokeWidth={1.8} aria-hidden="true" />
        </span>
        <h3>{item.title}</h3>
      </header>
      <p>{item.description}</p>
      <div className="dashboard-priority-status">{children}</div>
      <Link className="dashboard-priority-link" to={item.route}>
        {item.action}
        <copy.icons.arrow size={16} aria-hidden="true" />
      </Link>
    </article>
  );
}

function CountedPriority({ queue }: { queue: DashboardQueue }) {
  const item = copy.work.queues[queue];
  const result = useOverview()[queue];
  const status = useRef<HTMLParagraphElement>(null);
  function retry() {
    status.current?.focus();
    refreshOverview([queue]);
  }
  const failed = result === "failed";
  let label = copy.work.loading;
  if (typeof result === "object")
    label = result.totalCount === 0 ? item.empty : item.count(result.totalCount);
  if (failed) label = copy.work.error;

  return (
    <PriorityCard item={item} tone={queue}>
      <p role="status" ref={status} tabIndex={-1} data-error={Boolean(failed)}>
        {label}
      </p>
      {failed && (
        <button type="button" className="dashboard-queue-retry" onClick={retry}>
          {copy.work.retry(item.title)}
        </button>
      )}
    </PriorityCard>
  );
}

export function DashboardPriorities() {
  return (
    <section className="dashboard-work" aria-labelledby="dashboard-work-title">
      <h2 id="dashboard-work-title">{copy.work.title}</h2>
      <div className="dashboard-priorities">
        <CountedPriority queue="proposals" />
        <CountedPriority queue="assignments" />
        <PriorityCard item={copy.work.audit} tone="audit" />
      </div>
    </section>
  );
}
