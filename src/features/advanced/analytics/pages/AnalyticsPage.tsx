import { Link } from "react-router-dom";
import { WorkspaceHeading } from "@/components/layout/WorkspaceHeading";
import { WorkspaceMetrics } from "@/components/data-table/WorkspaceMetrics";
import { analyticsContent as copy } from "../content/analytics.content";

export function AnalyticsPage() {
  const average = copy.reviews.length
    ? Math.round(
        copy.reviews.reduce((sum, review) => sum + review.duration, 0) / copy.reviews.length,
      )
    : null;
  return (
    <section className="academic-workspace">
      <WorkspaceHeading title={copy.title} description={copy.description} />
      <WorkspaceMetrics
        items={[{ label: copy.average, value: average === null ? "—" : average + " " + copy.days }]}
      />
      <section className="academic-records academic-panel">
        <h2>{copy.reviewHeading}</h2>
        {!copy.reviews.length && <p>{copy.empty}</p>}
        {copy.reviews.map((review) => (
          <div key={review.title} className="academic-card-heading">
            <Link to={review.route}>{review.title}</Link>
            <strong>
              {review.duration} {copy.days}
            </strong>
          </div>
        ))}
      </section>
    </section>
  );
}
