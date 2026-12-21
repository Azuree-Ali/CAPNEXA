import { apiRequest, connected } from "@/lib/api/api-client";
import { assignedList } from "../schemas/projects.schema";
import { previewAssigned } from "../hooks/assignedPreview";
import type {
  AdminAssignedProjectQueryDto,
  AdminAssignedProjectListDto,
} from "../types/projects.types";
// [BACKEND-API] Directory GET /api/Admin/AssignedProjects · AdminAssignedProjectQueryDto -> AdminAssignedProjectListDto replaces previewAssigned.
export async function listAssigned(
  q: AdminAssignedProjectQueryDto,
  signal: AbortSignal,
): Promise<AdminAssignedProjectListDto> {
  await Promise.resolve();
  signal.throwIfAborted();
  if (!connected) return previewAssigned(q);
  const params = new URLSearchParams({ page: String(q.page), pageSize: String(q.pageSize) });
  if (q.title) params.set("title", q.title);
  if (q.teamCode) params.set("teamCode", q.teamCode);
  // [BACKEND-API] GET /api/Admin/AssignedProjects · AdminAssignedProjectQueryDto -> AdminAssignedProjectListDto replaces previewAssigned.
  return apiRequest(
    "/api/Admin/AssignedProjects?" + params,
    "GET",
    assignedList,
    undefined,
    signal,
  );
}
