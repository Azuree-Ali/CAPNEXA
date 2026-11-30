import { useEffect, useRef, useState, type ReactNode } from "react";
import { Link } from "react-router-dom";
import {
  dashboardContent as copy,
  type DashboardQueue,
  type DashboardQueueLink,
} from "../content/dashboard.content";
import { loadDashboardCount } from "../hooks/dashboard-queues";

type CountState = { count: number } | { failed: true } | null;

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
  const [result, setResult] = useState<CountState>(null);
  const [attempt, setAttempt] = useState(0);
  const status = useRef<HTMLParagraphElement>(null);

  useEffect(() => {
    const request = new AbortController();
    // [BACKEND-API] Read a queue total. GET /api/Admin/ProjectProposals or /api/Admin/ProjectAssignments/unassigned.
    // Request: AdminProposalQueryDto or AdminUnassignedProjectsQueryDto.
    // Response: AdminProposalListDto or AdminUnassignedProjectListDto, replacing the preview totalCount.
    void loadDashboardCount(queue, request.signal).then(
      (count) => {
        if (!request.signal.aborted) setResult({ count });
      },
      () => {
        if (!request.signal.aborted) setResult({ failed: true });
      },
    );
    return () => request.abort();
  }, [queue, attempt]);

  function retry() {
    status.current?.focus();
    setResult(null);
    setAttempt((value) => value + 1);
  }

  const failed = result && "failed" in result;
  let label = copy.work.loading;
  if (result && "count" in result)
    label = result.count === 0 ? item.empty : item.count(result.count);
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
