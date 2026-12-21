import { isObject } from "@/lib/api/api-client";
import { isAdminProjectSupervisorDto } from "@/features/assignments/schemas/assignments.schema";
import type { AdminAssignedProjectListDto } from "../types/projects.types";
export const validId = (n: unknown): n is number =>
  typeof n === "number" && Number.isInteger(n) && n > 0 && n <= 2147483647;
const count = (n: unknown) => n === 0 || validId(n);
export function assignedList(v: unknown): v is AdminAssignedProjectListDto {
  return (
    isObject(v) &&
    validId(v.page) &&
    validId(v.pageSize) &&
    v.pageSize <= 100 &&
    count(v.totalCount) &&
    count(v.totalPages) &&
    Array.isArray(v.items) &&
    v.items.every((p: unknown) => {
      if (
        !isObject(p) ||
        !validId(p.projectId) ||
        typeof p.title !== "string" ||
        !p.title.trim() ||
        !(p.description === null || typeof p.description === "string") ||
        !(
          p.reviewedAt === null ||
          (typeof p.reviewedAt === "string" && Number.isFinite(Date.parse(p.reviewedAt)))
        ) ||
        !isAdminProjectSupervisorDto(p.supervisor) ||
        !validId(p.supervisor.supervisorId)
      )
        return false;
      const t = p.team;
      return (
        isObject(t) &&
        validId(t.teamId) &&
        typeof t.name === "string" &&
        typeof t.teamCode === "string" &&
        count(t.maxMembers) &&
        count(t.memberCount) &&
        Array.isArray(t.members) &&
        t.members.every(
          (m: unknown) =>
            isObject(m) &&
            typeof m.userId === "string" &&
            !!m.userId.trim() &&
            typeof m.firstName === "string" &&
            typeof m.lastName === "string" &&
            typeof m.fullName === "string" &&
            typeof m.isLeader === "boolean" &&
            typeof m.roleLabel === "string",
        )
      );
    })
  );
}
