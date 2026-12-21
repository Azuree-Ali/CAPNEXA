import { previewProposals } from "@/features/dashboard/hooks/operationsPreview";
import { connected } from "@/lib/api/api-client";
import { listComparisonCandidates } from "../api/proposals.api";
import { manualProposalReview } from "../content/manualProposalReview.content";
import type {
  ProposalComparisonPageDto,
  ProposalComparisonQueryDto,
} from "../types/proposals.types";

export async function loadComparisonCandidates(
  projectId: number,
  request: ProposalComparisonQueryDto,
  signal: AbortSignal,
): Promise<ProposalComparisonPageDto> {
  // [BACKEND-API] GET /api/Admin/ProjectProposals/{projectId}/comparison-candidates.
  // Request: projectId and ProposalComparisonQueryDto. Response: ProposalComparisonPageDto replaces previewItems.
  if (connected) return listComparisonCandidates(projectId, request, signal);

  signal.throwIfAborted();
  const { previewItems, previewYear } = manualProposalReview;
  const yearOf = (label: string) => Number(label.slice(0, 4));
  const currentItems = (["Approved", "PendingReview"] as const).flatMap((status) =>
    previewProposals({ status, pageSize: 100 }).items.map(({ projectId, title, description }) => ({
      projectId,
      title,
      description,
      status,
      academicYear: `${previewYear}-${previewYear + 1}`,
    })),
  );
  const eligible = [...currentItems, ...previewItems]
    .filter((item) => {
      const year = yearOf(item.academicYear);
      return (
        item.projectId !== projectId &&
        year >= previewYear - 3 &&
        year <= previewYear &&
        (item.status === "Approved" || year === previewYear)
      );
    })
    .sort(
      (left, right) =>
        right.academicYear.localeCompare(left.academicYear) || left.projectId - right.projectId,
    );
  const search = request.search.toLowerCase();
  const matches = eligible.filter(
    (item) =>
      (!request.academicYearStart || yearOf(item.academicYear) === request.academicYearStart) &&
      (!request.status || item.status === request.status) &&
      (item.title.toLowerCase().includes(search) ||
        item.description?.toLowerCase().includes(search)),
  );
  const start = (request.page - 1) * request.pageSize;
  return {
    items: matches.slice(start, start + request.pageSize),
    page: request.page,
    pageSize: request.pageSize,
    totalCount: matches.length,
    totalPages: Math.ceil(matches.length / request.pageSize),
    currentAcademicYearStart: previewYear,
    historicalYearStarts: [
      ...new Set(
        eligible.map((item) => yearOf(item.academicYear)).filter((year) => year < previewYear),
      ),
    ],
  };
}
