import type { AdminAssignedProjectListItemDto } from "@/features/projects/types/projects.types";
export type ReviewState = "pending" | "changes" | "reviewed";
export interface SubmissionSeed {
  submissionId: number;
  projectId: number;
  milestoneId: number;
  title: string;
  fileName: string;
  version: number;
  submittedAt: string;
  dueAt: string;
  review: ReviewState;
  status: "Submitted";
  fileSizeBytes: number;
  history?: string;
}
export interface SubmissionRecord extends SubmissionSeed {
  project: AdminAssignedProjectListItemDto;
  isLatest: boolean;
  isLate: boolean;
}
