import type { AdminProjectSupervisorDto } from "@/features/assignments/types/assignments.types";
export interface AdminAssignedProjectQueryDto {
  title: string;
  teamCode: string;
  page: number;
  pageSize: number;
}
export interface AdminAssignedProjectListDto {
  items: AdminAssignedProjectListItemDto[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}
export interface AdminAssignedProjectListItemDto {
  projectId: number;
  title: string;
  description: string | null;
  reviewedAt: string | null;
  team: AdminAssignedProjectTeamDto;
  supervisor: AdminProjectSupervisorDto;
}
export interface AdminAssignedProjectTeamDto {
  teamId: number;
  name: string;
  teamCode: string;
  maxMembers: number;
  memberCount: number;
  members: AdminAssignedProjectMemberDto[];
}
export interface AdminAssignedProjectMemberDto {
  userId: string;
  firstName: string;
  lastName: string;
  fullName: string;
  isLeader: boolean;
  roleLabel: string;
}
