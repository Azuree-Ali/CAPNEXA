import { useEffect, useState } from "react";
import { TableSkeleton } from "@/components/feedback/Skeleton";
import { ApiHttpError, connected } from "@/lib/api/api-client";
import { manualProposalReview as copy } from "../content/manualProposalReview.content";
import { loadComparisonCandidates } from "../hooks/proposalComparison";
import type {
  ProposalComparisonItemDto,
  ProposalComparisonPageDto,
  ProposalComparisonQueryDto,
} from "../types/proposals.types";

interface ArchiveResult {
  request: ProposalComparisonQueryDto;
  data?: ProposalComparisonPageDto;
  error?: string;
}

function archiveYear(year: number) {
  return `${year}–${year + 1}`;
}

function candidateKind(item: ProposalComparisonItemDto, currentYear?: number) {
  if (item.status === "PendingReview") return copy.competingProposal;
  return Number(item.academicYear.slice(0, 4)) === currentYear
    ? copy.currentProject
    : copy.historical;
}

function archiveError(error: unknown) {
  if (error instanceof ApiHttpError) {
    if (error.status === 404 || error.status === 503) return copy.unavailable;
    if (error.status === 403) return copy.forbidden;
  }
  return copy.error;
}

export function ProposalArchive({
  projectId,
  selected,
  onToggle,
  onArchiveRead,
}: {
  projectId: number;
  selected: readonly ProposalComparisonItemDto[];
  onToggle: (item: ProposalComparisonItemDto) => void;
  onArchiveRead: () => void;
}) {
  const [requestedReview, setRequestedReview] = useState(false);
  const [keywords, setKeywords] = useState("");
  const [request, setRequest] = useState<ProposalComparisonQueryDto>({
    search: "",
    page: 1,
    pageSize: 4,
  });
  const [result, setResult] = useState<ArchiveResult>();
  const [metadata, setMetadata] =
    useState<
      Pick<ProposalComparisonPageDto, "currentAcademicYearStart" | "historicalYearStarts">
    >();
  const current = result?.request === request ? result : undefined;
  const pageData = current?.data;
  const currentYear = metadata?.currentAcademicYearStart;
  const years =
    currentYear === undefined ? [] : Array.from({ length: 4 }, (_, i) => currentYear - i);
  const missing = years.slice(1).filter((year) => !metadata?.historicalYearStarts.includes(year));

  useEffect(() => {
    const abort = new AbortController();
    // [BACKEND-API] GET /api/Admin/ProjectProposals/{projectId}/comparison-candidates.
    // Request: projectId and ProposalComparisonQueryDto. Response: ProposalComparisonPageDto replaces previewItems.
    loadComparisonCandidates(projectId, request, abort.signal).then(
      (data) => {
        if (abort.signal.aborted) return;
        if (requestedReview || request.page > 1) onArchiveRead();
        setMetadata(data);
        setResult({ request, data });
      },
      (error: unknown) => {
        if (!abort.signal.aborted) setResult({ request, error: archiveError(error) });
      },
    );
    return () => abort.abort();
  }, [projectId, request, requestedReview, onArchiveRead]);

  return (
    <section
      className="academic-records proposal-review-panel"
      aria-labelledby="proposal-archive-title"
    >
      <div className="proposal-review-intro">
        <h2 id="proposal-archive-title">
          <copy.archiveIcon size={19} strokeWidth={1.75} aria-hidden="true" />
          {copy.archiveTitle}
        </h2>
        <p>{copy.archiveHelp}</p>
        {!connected && <small>{copy.demo}</small>}
      </div>
      <form
        className="academic-tools proposal-archive-form"
        onSubmit={(event) => {
          event.preventDefault();
          setRequestedReview(true);
          setRequest({ ...request, page: 1, search: keywords.trim() });
        }}
      >
        <label>
          <span>{copy.searchLabel}</span>
          <input
            type="search"
            value={keywords}
            maxLength={200}
            onChange={(event) => setKeywords(event.target.value)}
          />
        </label>
        <button type="submit">{copy.searchButton}</button>
        <label>
          <span>{copy.yearLabel}</span>
          <select
            value={request.academicYearStart ?? ""}
            disabled={!years.length}
            onChange={(event) => {
              setRequestedReview(true);
              const value = event.target.value;
              setRequest({
                ...request,
                academicYearStart: value ? Number(value) : undefined,
                page: 1,
              });
            }}
          >
            <option value="">{copy.allYears}</option>
            {years.map((year) => (
              <option key={year} value={year}>
                {archiveYear(year)}
              </option>
            ))}
          </select>
        </label>
        <label>
          <span>{copy.statusLabel}</span>
          <select
            value={request.status ?? ""}
            onChange={(event) => {
              setRequestedReview(true);
              const value = event.target.value;
              setRequest({
                ...request,
                status: value === "Approved" || value === "PendingReview" ? value : undefined,
                page: 1,
              });
            }}
          >
            <option value="">{copy.allStatuses}</option>
            <option value="Approved">{copy.statuses.Approved}</option>
            <option value="PendingReview">{copy.statuses.PendingReview}</option>
          </select>
        </label>
      </form>
      <div className="proposal-review-results">
        {!current && (
          <div role="status">
            <p>{copy.loading}</p>
            <TableSkeleton rows={3} columns={2} />
          </div>
        )}
        {current?.error && (
          <div className="proposal-archive-error">
            <p role="alert">{current.error}</p>
            <button type="button" onClick={() => setRequest({ ...request })}>
              {copy.retry}
            </button>
          </div>
        )}
        {pageData && (
          <>
            {missing.length > 0 && (
              <p className="proposal-archive-notice" role="status">
                {missing.length === 3
                  ? copy.missingHistory
                  : `${copy.partialHistory} · ${missing.map(archiveYear).join(", ")}`}
              </p>
            )}
            {pageData.items.length === 0 ? (
              <p role="status">{copy.noMatches}</p>
            ) : (
              <ul className="proposal-archive-results">
                {pageData.items.map((item) => (
                  <li key={item.projectId}>
                    <div>
                      <strong>{item.title}</strong>
                      <small>
                        {candidateKind(item, currentYear)} · {item.academicYear} · {copy.reference}
                        {item.projectId}
                      </small>
                    </div>
                    <button
                      type="button"
                      aria-label={`${copy.compare} ${item.title}`}
                      aria-pressed={selected.some(({ projectId }) => projectId === item.projectId)}
                      onClick={() => onToggle(item)}
                    >
                      {copy.compare}
                    </button>
                  </li>
                ))}
              </ul>
            )}
            {(pageData.totalPages > 1 || request.page > 1) && (
              <nav className="academic-tools operation-pagination" aria-label={copy.pagination}>
                <button
                  type="button"
                  disabled={request.page <= 1}
                  onClick={() => setRequest({ ...request, page: request.page - 1 })}
                >
                  {copy.previous}
                </button>
                <span>
                  {copy.page} {request.page} / {Math.max(request.page, pageData.totalPages)}
                </span>
                <button
                  type="button"
                  disabled={request.page >= pageData.totalPages}
                  onClick={() => setRequest({ ...request, page: request.page + 1 })}
                >
                  {copy.next}
                </button>
              </nav>
            )}
          </>
        )}
      </div>
    </section>
  );
}
