import { useCallback, useState } from "react";
import { manualProposalReview as copy } from "../content/manualProposalReview.content";
import type {
  AdminProposalDetailDto,
  ProposalDecision,
  ProposalComparisonItemDto,
} from "../types/proposals.types";
import { ProposalArchive } from "./ProposalArchive";
import { ProposalDecisionDialog } from "./ProposalDecisionDialog";
import "./proposal-review.css";

export function ManualProposalReview({
  proposal,
  onRejected,
}: {
  proposal: AdminProposalDetailDto;
  onRejected: () => void;
}) {
  const [selectedProjects, setSelectedProjects] = useState<ProposalComparisonItemDto[]>([]);
  const [decision, setDecision] = useState<ProposalDecision | null>(null);
  const [archiveRead, setArchiveRead] = useState(false);
  const markArchiveRead = useCallback(() => setArchiveRead(true), []);

  function toggle(item: ProposalComparisonItemDto) {
    setArchiveRead(true);
    setSelectedProjects((items) =>
      items.some((entry) => entry.projectId === item.projectId)
        ? items.filter((entry) => entry.projectId !== item.projectId)
        : [...items, item],
    );
  }

  function remove(projectId: number) {
    setSelectedProjects((items) => items.filter((item) => item.projectId !== projectId));
  }

  return (
    <>
      <ProposalArchive
        projectId={proposal.projectId}
        selected={selectedProjects}
        onToggle={toggle}
        onArchiveRead={markArchiveRead}
      />
      <section
        className="academic-records proposal-review-panel"
        aria-labelledby="proposal-comparison-title"
      >
        <div className="proposal-review-intro">
          <h2 id="proposal-comparison-title">
            <copy.comparisonIcon size={19} strokeWidth={1.75} aria-hidden="true" />
            {copy.comparisonTitle}
          </h2>
          <p>{copy.comparisonHelp}</p>
        </div>
        {selectedProjects.length === 0 ? (
          <p className="proposal-review-results" role="status">
            {copy.noSelection}
          </p>
        ) : (
          <ul className="proposal-comparisons">
            {selectedProjects.map((item) => (
              <li key={item.projectId}>
                <article className="proposal-comparison-item">
                  <small>
                    {copy.currentProposal} · {copy.reference}
                    {proposal.projectId}
                  </small>
                  <h3>{proposal.title}</h3>
                  <p>{proposal.description || copy.noDescription}</p>
                </article>
                <article className="proposal-comparison-item">
                  <small>
                    {item.academicYear} · {copy.statuses[item.status]} · {copy.reference}
                    {item.projectId}
                  </small>
                  <h3>{item.title}</h3>
                  <p>{item.description || copy.noDescription}</p>
                  <button
                    type="button"
                    aria-label={`${copy.remove} ${item.title}`}
                    onClick={() => remove(item.projectId)}
                  >
                    {copy.remove}
                  </button>
                </article>
              </li>
            ))}
          </ul>
        )}
      </section>
      <section
        className="academic-records proposal-review-panel"
        aria-labelledby="proposal-decision-title"
      >
        <div className="proposal-review-intro">
          <h2 id="proposal-decision-title">{copy.decisionTitle}</h2>
        </div>
        <div className="proposal-review-decision">
          {selectedProjects.length > 0 && (
            <p className="proposal-decision-references">
              <strong>{copy.selectedReferences}</strong>
              {selectedProjects.map((item) => (
                <span key={item.projectId}>
                  #{item.projectId} · {item.title} · {item.academicYear}
                </span>
              ))}
            </p>
          )}
          <div className="operation-actions">
            {(["approve", "reject"] as const).map((action) => {
              const Icon = copy.actionIcons[action];
              return (
                <button
                  key={action}
                  type="button"
                  data-action={action}
                  onClick={() => setDecision(action)}
                >
                  <Icon size={17} strokeWidth={1.75} aria-hidden="true" />
                  {copy[action]}
                </button>
              );
            })}
          </div>
        </div>
      </section>
      {decision && (
        <ProposalDecisionDialog
          action={decision}
          proposal={proposal}
          archiveRead={archiveRead}
          selectedProjects={selectedProjects}
          onDismiss={() => setDecision(null)}
          onRejected={onRejected}
        />
      )}
    </>
  );
}
