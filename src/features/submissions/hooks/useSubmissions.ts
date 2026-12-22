import { useEffect, useState } from "react";
import { connected } from "@/lib/api/api-client";
import { previewAssigned } from "@/features/projects/hooks/assignedPreview";
import { submissionsContent as copy } from "../content/submissions.content";
import type { SubmissionRecord } from "../types/submissions.types";

function previewFiles(): SubmissionRecord[] {
  if (connected) throw new Error(copy.error);
  const projects = previewAssigned({
    title: "",
    teamCode: "",
    page: 1,
    pageSize: Number.MAX_SAFE_INTEGER,
  }).items;
  const byProject = new Map(projects.map((project) => [project.projectId, project]));
  const latest = new Map<number, number>();
  for (const row of copy.records) {
    latest.set(row.milestoneId, Math.max(row.version, latest.get(row.milestoneId) ?? 0));
  }
  return copy.records
    .flatMap((item) => {
      const project = byProject.get(item.projectId);
      const isLatest = latest.get(item.milestoneId) === item.version;
      const isLate = new Date(item.submittedAt).getTime() > new Date(item.dueAt).getTime();
      return project ? [{ ...item, project, isLatest, isLate }] : [];
    })
    .sort((a, b) => b.submittedAt.localeCompare(a.submittedAt));
}
type Result = { status: "loading" | "error" } | { status: "ready"; rows: SubmissionRecord[] };
export function useSubmissions() {
  const [result, set] = useState<Result>({ status: "loading" });
  const [revision, reload] = useState(0);
  useEffect(() => {
    let active = true;
    Promise.resolve()
      .then(previewFiles)
      .then(
        (rows) => {
          if (active) set({ status: "ready", rows });
        },
        () => {
          if (active) set({ status: "error" });
        },
      );
    return () => {
      active = false;
    };
  }, [revision]);
  return {
    result,
    retry: () => {
      set({ status: "loading" });
      reload((n) => n + 1);
    },
  };
}
export function uploaded(iso: string) {
  return new Date(iso).toLocaleString("en-GB", {
    timeZone: "UTC",
    dateStyle: "medium",
    timeStyle: "short",
  });
}
