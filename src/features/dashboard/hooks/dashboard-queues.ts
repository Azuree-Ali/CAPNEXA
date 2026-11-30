import { listUnassigned } from "@/features/assignments/api/assignments.api";
import { listProposals } from "@/features/proposals/api/proposals.api";
import { connected } from "@/lib/api/api-client";
import type { DashboardQueue } from "../content/dashboard.content";
import { previewProposals, previewUnassigned } from "./operationsPreview";

export async function loadDashboardCount(queue: DashboardQueue, signal: AbortSignal) {
  const page = { page: 1 };
  if (queue === "proposals") {
    const query = { ...page, status: "PendingReview" as const };
    // [BACKEND-API] Count pending proposals. GET /api/Admin/ProjectProposals.
    // Request: AdminProposalQueryDto; Response: AdminProposalListDto replaces the preview queue count.
    const list = connected ? await listProposals(query, signal) : previewProposals(query);
    return list.totalCount;
  }

  // [BACKEND-API] Count approved projects awaiting assignment. GET /api/Admin/ProjectAssignments/unassigned.
  // Request: AdminUnassignedProjectsQueryDto; Response: AdminUnassignedProjectListDto replaces the preview queue count.
  const list = connected ? await listUnassigned(page, signal) : previewUnassigned(page);
  return list.totalCount;
}
