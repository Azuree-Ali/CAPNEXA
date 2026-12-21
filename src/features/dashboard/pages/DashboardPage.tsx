import { useEffect } from "react";
import { Link } from "react-router-dom";
import { connected } from "@/lib/api/api-client";
import { DashboardPriorities } from "../components/DashboardPriorities";
import { dashboardContent as copy } from "../content/dashboard.content";
import { AllocationList, QueueList } from "../components/DashboardPanels";
import { refreshOverview, useOverview } from "../hooks/overview";
import "@/styles/overview.css";

export function DashboardPage() {
  const state = useOverview();
  useEffect(() => {
    document.title = copy.documentTitle;
    if (connected) refreshOverview();
  }, []);
  function exportOverview() {
    const rows = [[copy.metricColumn, copy.valueColumn]];
    for (const { id, label } of [
      ...copy.metrics,
      { id: "proposals" as const, label: copy.work.queues.proposals.title },
      { id: "assignments" as const, label: copy.work.queues.assignments.title },
    ]) {
      const result = state[id];
      if (typeof result !== "object") return;
      rows.push([label, String(result.totalCount)]);
    }
    const csv = rows
      .map((row) => row.map((cell) => '"' + cell.replaceAll('"', '""') + '"').join(","))
      .join("\r\n");
    const url = URL.createObjectURL(new Blob(["\uFEFF", csv], { type: "text/csv;charset=utf-8" }));
    const link = document.createElement("a");
    link.href = url;
    link.download = copy.exportFilename;
    link.click();
    window.setTimeout(() => URL.revokeObjectURL(url), 1000);
  }
  return (
    <div className="admin-dashboard">
      <header className="dashboard-heading">
        <img src={copy.campusImage} alt="" className="campus-illustration" />
        <div>
          <div className="dashboard-context">
            <copy.icons.campus size={17} aria-hidden="true" />
            {copy.liveContext}
            <span className="dashboard-mode" data-connected={connected}>
              {connected ? copy.live : copy.preview}
            </span>
          </div>
          <h1>{copy.title}</h1>
          <p>{copy.description}</p>
        </div>
        <div className="overview-actions">
          <button
            type="button"
            onClick={() => refreshOverview()}
            title={copy.refresh}
            aria-label={copy.refresh}
          >
            <copy.icons.refresh size={17} aria-hidden="true" />
          </button>
          {!connected && (
            <button type="button" onClick={exportOverview}>
              <copy.icons.export size={16} aria-hidden="true" />
              {copy.export}
            </button>
          )}
        </div>
      </header>
      <section className="dashboard-snapshot" aria-labelledby="dashboard-snapshot-title">
        <header>
          <h2 id="dashboard-snapshot-title">{copy.snapshotTitle}</h2>
          <p>{copy.cohort}</p>
        </header>
        <ul className="dashboard-metrics">
          {copy.metrics.map(({ id, label, route, detail, icon: Icon }) => {
            const result = state[id];
            return (
              <li key={id}>
                <Link to={route} data-metric={id}>
                  <span className="dashboard-metric-icon">
                    <Icon size={23} aria-hidden="true" />
                  </span>
                  <span className="metric-body">
                    {label}
                    <small>{detail}</small>
                  </span>
                  <strong
                    role="status"
                    className={
                      typeof result === "object" ? undefined : "dashboard-metric-unavailable"
                    }
                  >
                    {typeof result === "object"
                      ? result.totalCount.toLocaleString("en")
                      : result === "failed"
                        ? copy.unavailable
                        : copy.loading}
                  </strong>
                </Link>
                {result === "failed" && (
                  <button className="dashboard-queue-retry" onClick={() => refreshOverview([id])}>
                    {copy.work.retry(label)}
                  </button>
                )}
              </li>
            );
          })}
        </ul>
      </section>
      <DashboardPriorities />
      <div className="overview-lists">
        <AllocationList />
        <div className="overview-queues">
          <QueueList queue="proposals" />
          <QueueList queue="assignments" />
        </div>
      </div>
    </div>
  );
}
