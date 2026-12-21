import { recordsChanged } from "@/features/dashboard/hooks/overviewChanges";
import { connected } from "@/lib/api/api-client";
import { applyPreviewChange } from "@/features/dashboard/hooks/operationsPreview";
import { reviewProposal } from "../api/proposals.api";
import type { ProposalDecision } from "../types/proposals.types";

// [BACKEND-API] Record the admin decision. PUT /api/Admin/ProjectProposals/{projectId}/review.
// ReviewProjectProposalDto -> AdminProposalDetailDto in live mode.
export async function saveProposalDecision(
  action: ProposalDecision,
  projectId: number,
  reason: string,
  signal: AbortSignal,
): Promise<void> {
  signal.throwIfAborted();
  if (!connected) {
    applyPreviewChange(action, String(projectId), reason);
    return;
  }
  // [BACKEND-API] Persist the decision. PUT /api/Admin/ProjectProposals/{projectId}/review.
  // ReviewProjectProposalDto -> AdminProposalDetailDto.
  await reviewProposal(
    projectId,
    {
      decision: action === "approve" ? "Approved" : "Rejected",
      reason: reason.trim() || null,
    },
    signal,
  );
  recordsChanged("proposals", "assignments");
}
