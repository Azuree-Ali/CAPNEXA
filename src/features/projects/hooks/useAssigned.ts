import { publishDirectoryCount } from "@/features/dashboard/hooks/overview";
import { useEffect, useState } from "react";
import { ApiHttpError } from "@/lib/api/api-client";
import { listAssigned } from "../api/projects.api";
import type {
  AdminAssignedProjectListDto,
  AdminAssignedProjectListItemDto,
} from "../types/projects.types";
import { projectsContent as copy } from "../content/projects.content";
import { validId } from "../schemas/projects.schema";
export function supervisorName({ supervisor: s }: AdminAssignedProjectListItemDto) {
  return [s.firstName, s.lastName].join(" ").trim() || s.email || String(s.supervisorId);
}
export function reviewed({ reviewedAt }: AdminAssignedProjectListItemDto) {
  return reviewedAt
    ? new Date(reviewedAt).toLocaleDateString("en-GB", { dateStyle: "medium", timeZone: "UTC" })
    : copy.missing;
}
const directoryPageSize = 5;
export function useAssigned(params: URLSearchParams, id?: number) {
  const title = params.get("title")?.trim() ?? "",
    teamCode = params.get("teamCode")?.trim() ?? "";
  const requested = Number(params.get("page"));
  const page =
    validId(requested) && requested <= Math.floor(2147483647 / directoryPageSize) ? requested : 1;
  const [revision, retry] = useState(0);
  const key = JSON.stringify([title, teamCode, page, id, revision]);
  const [result, set] = useState<{
    key: string;
    data?: AdminAssignedProjectListDto;
    error?: string;
  }>();
  useEffect(() => {
    const controller = new AbortController();
    const { signal } = controller;
    async function load() {
      // [BACKEND-API] Restore directory context GET /api/Admin/AssignedProjects · AdminAssignedProjectQueryDto -> AdminAssignedProjectListDto replaces previewAssigned.
      const first = await listAssigned(
        { title, teamCode, page, pageSize: directoryPageSize },
        signal,
      );
      if (
        !id ||
        first.items.some((p) => p.projectId === id) ||
        (!teamCode && !title && first.totalPages <= 1 && page === 1)
      )
        return first;
      // No item endpoint exists. Resolve a deep link against assigned records only.
      let limit = 1;
      for (let index = 1; index <= limit; index++) {
        // [BACKEND-API] Locate assigned ID GET /api/Admin/AssignedProjects · AdminAssignedProjectQueryDto -> AdminAssignedProjectListDto replaces previewAssigned.
        const batch = await listAssigned(
          { title: "", teamCode: "", page: index, pageSize: 100 },
          signal,
        );
        if (index === 1) limit = batch.totalPages;
        if (!batch.items.length || batch.items.some((p) => p.projectId === id)) return batch;
      }
      return first;
    }
    if (id === undefined || validId(id))
      load().then(
        (data) => {
          if (!signal.aborted) {
            if (!title && !teamCode) publishDirectoryCount("projects", data.totalCount);
            set({ key, data });
          }
        },
        (e: unknown) => {
          if (!signal.aborted)
            set({
              key,
              error: e instanceof ApiHttpError && e.status === 403 ? copy.forbidden : copy.error,
            });
        },
      );
    return () => controller.abort();
  }, [key, title, teamCode, page, id]);
  return {
    ...(result?.key === key ? result : {}),
    retry: () => retry((n) => n + 1),
    title,
    teamCode,
    page,
  };
}
