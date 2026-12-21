import { assignedPreviewSource } from "@/features/dashboard/hooks/operationsPreview";
import { projectsContent as copy } from "../content/projects.content";
import type {
  AdminAssignedProjectQueryDto,
  AdminAssignedProjectListDto,
  AdminAssignedProjectListItemDto,
} from "../types/projects.types";
export function previewAssigned({
  page,
  pageSize,
  title,
  teamCode,
}: AdminAssignedProjectQueryDto): AdminAssignedProjectListDto {
  const { proposals, supervisors } = assignedPreviewSource();
  const rows = proposals
    .flatMap((p): AdminAssignedProjectListItemDto[] => {
      const s = supervisors.find((f) =>
        f.assignedProjects.some((a) => a.projectId === p.projectId),
      );
      if (
        !s ||
        p.status !== "Approved" ||
        !p.title.toLowerCase().includes(title.toLowerCase()) ||
        !p.team.teamCode.toLowerCase().includes(teamCode.toLowerCase())
      )
        return [];
      const {
        supervisorId,
        userId,
        firstName,
        lastName,
        email,
        maxProjects,
        assignedProjectsCount,
        availableCapacity,
      } = s;
      return [
        {
          projectId: p.projectId,
          title: p.title,
          description: p.description,
          reviewedAt: p.review?.reviewedAt ?? null,
          supervisor: {
            supervisorId,
            userId,
            firstName,
            lastName,
            email,
            maxProjects,
            assignedProjectsCount,
            availableCapacity,
          },
          team: {
            ...p.team,
            members: p.team.members.map((m) => ({
              userId: m.userId,
              firstName: m.firstName,
              lastName: m.lastName,
              fullName: m.firstName + " " + m.lastName,
              isLeader: m.isLeader,
              roleLabel: m.isLeader ? copy.lead : copy.member,
            })),
          },
        },
      ];
    })
    .sort(
      (a, b) => (b.reviewedAt ?? "").localeCompare(a.reviewedAt ?? "") || a.projectId - b.projectId,
    );
  return {
    items: rows.slice((page - 1) * pageSize, page * pageSize),
    page,
    pageSize,
    totalCount: rows.length,
    totalPages: Math.ceil(rows.length / pageSize),
  };
}
