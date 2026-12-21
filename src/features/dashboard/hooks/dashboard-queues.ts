import type { AdminUnassignedProjectListItemDto } from "@/features/assignments/types/assignments.types";
import { listUnassigned } from "@/features/assignments/api/assignments.api";
import { listProposals } from "@/features/proposals/api/proposals.api";
import { listStudents } from "@/features/students/api/students.api";
import { listSupervisors } from "@/features/supervisors/api/supervisors.api";
import { listAssigned } from "@/features/projects/api/projects.api";
import { previewAssigned } from "@/features/projects/hooks/assignedPreview";
import {
  previewProposals,
  previewStudents,
  previewSupervisors,
  previewUnassigned,
} from "./operationsPreview";
import type { OverviewKey } from "./overviewChanges";
import type { AdminProposalListItemDto } from "@/features/proposals/types/proposals.types";
import type { AdminSupervisorListItemDto } from "@/features/supervisors/types/supervisors.types";

export interface OverviewResult {
  totalCount: number;
  faculty?: readonly AdminSupervisorListItemDto[];
  awaiting?: readonly AdminUnassignedProjectListItemDto[];
  pending?: readonly AdminProposalListItemDto[];
}
const page = { page: 1 };
const directory = { ...page, pageSize: 1 };
const projects = { ...directory, title: "", teamCode: "" };
const faculty = { ...page, pageSize: 20 };
const pending = { ...page, status: "PendingReview" };
export function previewResult(key: OverviewKey): OverviewResult {
  switch (key) {
    case "students":
      return { totalCount: previewStudents(directory).totalCount };
    case "projects":
      return { totalCount: previewAssigned(projects).totalCount };
    case "supervisors": {
      const result = previewSupervisors(faculty);
      return { totalCount: result.totalCount, faculty: result.items };
    }
    case "proposals": {
      const result = previewProposals(pending);
      return { totalCount: result.totalCount, pending: result.items };
    }
    case "assignments": {
      const result = previewUnassigned(page);
      return { totalCount: result.totalCount, awaiting: result.items };
    }
  }
}

// [BACKEND-API] Admin directory and work queue GETs below use the same query/list DTOs as the directories.
export async function liveResult(key: OverviewKey, signal: AbortSignal): Promise<OverviewResult> {
  switch (key) {
    case "students":
      // [BACKEND-API] Count GET /api/Admin/Students · AdminStudentQueryDto -> AdminStudentListDto.
      return { totalCount: (await listStudents(directory, signal)).totalCount };
    case "projects":
      // [BACKEND-API] Count GET /api/Admin/AssignedProjects · AdminAssignedProjectQueryDto -> AdminAssignedProjectListDto.
      return { totalCount: (await listAssigned(projects, signal)).totalCount };
    case "supervisors": {
      // [BACKEND-API] Workload GET /api/Admin/Supervisors · AdminSupervisorQueryDto -> AdminSupervisorListDto.
      const result = await listSupervisors(faculty, signal);
      return { totalCount: result.totalCount, faculty: result.items };
    }
    case "proposals": {
      // [BACKEND-API] Pending GET /api/Admin/ProjectProposals · AdminProposalQueryDto -> AdminProposalListDto.
      const result = await listProposals(pending, signal);
      return { totalCount: result.totalCount, pending: result.items };
    }
    case "assignments": {
      // [BACKEND-API] Awaiting faculty GET /api/Admin/ProjectAssignments/unassigned · AdminUnassignedProjectsQueryDto -> AdminUnassignedProjectListDto.
      const result = await listUnassigned(page, signal);
      return { totalCount: result.totalCount, awaiting: result.items };
    }
  }
}
