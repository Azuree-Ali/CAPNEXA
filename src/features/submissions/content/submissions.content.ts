import {
  FileText,
  Search,
  ChevronLeft,
  ChevronRight,
  X,
  ArrowUpRight,
  History,
  Clock3,
  CircleCheck,
  MessageSquareText,
  Files,
  type LucideIcon,
} from "lucide-react";
import type { SubmissionSeed, ReviewState } from "../types/submissions.types";
export interface SubmissionMonitoringContent {
  title: string;
  description: string;
  search: string;
  placeholder: string;
  clear: string;
  all: string;
  versions: string;
  history: string;
  empty: string;
  retry: string;
  loading: string;
  error: string;
  close: string;
  previous: string;
  next: string;
  uploadStatus: string;
  fileSize: (bytes: number) => string;
  uploaded: string;
  deadline: string;
  late: string;
  supervisor: string;
  project: string;
  file: string;
  review: string;
  current: string;
  previousVersion: string;
  single: string;
  icons: Record<
    "file" | "search" | "previous" | "next" | "close" | "open" | "history" | "all" | ReviewState,
    LucideIcon
  >;
  reviews: Record<ReviewState, string>;
  results: (count: number) => string;
  page: (n: number, total: number) => string;
  version: (n: number) => string;
  records: readonly SubmissionSeed[];
}
const unifiedDeadline = "2026-12-10T23:59:00Z";
export const submissionsContent: SubmissionMonitoringContent = {
  title: "Submission monitoring",
  description: "Each document shows its most recent upload. Open it to see previous versions.",
  search: "Search submissions",
  placeholder: "Search documents, teams or supervisors",
  clear: "Clear filters",
  all: "All documents",
  versions: "Upload history",
  history: "Review history",
  empty: "No documents match your search and review status.",
  retry: "Retry",
  loading: "Loading submissions…",
  error: "Unable to load submissions.",
  close: "Close details",
  previous: "Previous",
  next: "Next",
  uploadStatus: "Upload status",
  fileSize: (bytes) =>
    new Intl.NumberFormat("en-GB", {
      style: "unit",
      unit: "kilobyte",
      maximumFractionDigits: 1,
    }).format(bytes / 1000),
  uploaded: "Submitted (UTC)",
  deadline: "Deadline (UTC)",
  late: "Late",
  supervisor: "Supervisor",
  project: "Project & team",
  file: "Document",
  review: "Review status",
  current: "Current",
  previousVersion: "Earlier upload",
  single: "This is the first upload of this document.",
  icons: {
    file: FileText,
    search: Search,
    previous: ChevronLeft,
    next: ChevronRight,
    close: X,
    open: ArrowUpRight,
    history: History,
    all: Files,
    pending: Clock3,
    changes: MessageSquareText,
    reviewed: CircleCheck,
  },
  reviews: { pending: "Awaiting review", changes: "Changes requested", reviewed: "Reviewed" },
  results: (n) => (n === 1 ? "1 document" : n + " documents"),
  page: (n, total) => "Page " + n + " of " + total,
  version: (n) => "Version " + n,
  records: [
    {
      submissionId: 26,
      projectId: 1,
      title: "Atlas design brief",
      milestoneId: 101,
      fileName: "atlas-design-v2.pdf",
      version: 2,
      submittedAt: "2026-12-12T14:30:00Z",
      dueAt: unifiedDeadline,
      review: "pending",
      status: "Submitted",
      fileSizeBytes: 831270,
      history: "/admin/reviews/atlas-design",
    },
    {
      submissionId: 25,
      projectId: 7,
      title: "Transit demand model",
      milestoneId: 102,
      fileName: "demand-model-v2.pdf",
      version: 2,
      submittedAt: "2026-12-11T13:30:00Z",
      dueAt: unifiedDeadline,
      review: "pending",
      status: "Submitted",
      fileSizeBytes: 512400,
    },
    {
      submissionId: 14,
      projectId: 7,
      title: "Transit demand model",
      milestoneId: 102,
      fileName: "baseline-demand.pdf",
      version: 1,
      submittedAt: "2026-12-10T12:15:00Z",
      dueAt: unifiedDeadline,
      status: "Submitted",
      fileSizeBytes: 420180,
      review: "pending",
    },
    {
      submissionId: 23,
      projectId: 8,
      title: "Manuscript index",
      milestoneId: 103,
      fileName: "manuscript-index-v1.pdf",
      version: 1,
      submittedAt: "2026-12-10T11:30:00Z",
      dueAt: unifiedDeadline,
      review: "reviewed",
      status: "Submitted",
      fileSizeBytes: 91200,
    },
    {
      submissionId: 22,
      projectId: 9,
      title: "Sensor calibration",
      milestoneId: 104,
      fileName: "sensor-tests-v1.pdf",
      version: 1,
      submittedAt: "2026-12-09T10:30:00Z",
      dueAt: unifiedDeadline,
      review: "changes",
      status: "Submitted",
      fileSizeBytes: 300140,
    },
    {
      submissionId: 21,
      projectId: 10,
      title: "Lecture search prototype",
      milestoneId: 105,
      fileName: "lecture-search-v1.pdf",
      version: 1,
      submittedAt: "2026-12-08T09:30:00Z",
      dueAt: unifiedDeadline,
      review: "pending",
      status: "Submitted",
      fileSizeBytes: 811012,
    },
    {
      submissionId: 20,
      projectId: 11,
      title: "Water sampling protocol",
      milestoneId: 106,
      fileName: "sampling-plan-v1.pdf",
      version: 1,
      submittedAt: "2026-12-07T15:30:00Z",
      dueAt: unifiedDeadline,
      review: "reviewed",
      status: "Submitted",
      fileSizeBytes: 399001,
    },
    {
      submissionId: 19,
      projectId: 12,
      title: "Image classification tests",
      milestoneId: 107,
      fileName: "crop-tests-v1.pdf",
      version: 1,
      submittedAt: "2026-12-06T14:30:00Z",
      dueAt: unifiedDeadline,
      review: "pending",
      status: "Submitted",
      fileSizeBytes: 195690,
    },
    {
      submissionId: 18,
      projectId: 1,
      title: "Atlas design brief",
      milestoneId: 101,
      fileName: "atlas-design-v1.pdf",
      version: 1,
      submittedAt: "2026-12-05T13:30:00Z",
      dueAt: unifiedDeadline,
      review: "changes",
      status: "Submitted",
      fileSizeBytes: 633981,
      history: "/admin/reviews/atlas-design",
    },
    {
      submissionId: 17,
      projectId: 13,
      title: "Dataset metadata schema",
      milestoneId: 108,
      fileName: "dataset-schema-v1.pdf",
      version: 1,
      submittedAt: "2026-12-04T12:30:00Z",
      dueAt: unifiedDeadline,
      review: "reviewed",
      status: "Submitted",
      fileSizeBytes: 450013,
    },
    {
      submissionId: 16,
      projectId: 14,
      title: "Seat allocation rules",
      milestoneId: 109,
      fileName: "seat-allocation-v1.pdf",
      version: 1,
      submittedAt: "2026-12-03T11:30:00Z",
      dueAt: unifiedDeadline,
      review: "pending",
      status: "Submitted",
      fileSizeBytes: 311058,
    },
    {
      submissionId: 15,
      projectId: 15,
      title: "Donation pickup flow",
      milestoneId: 110,
      fileName: "pickup-flow-v1.pdf",
      version: 1,
      submittedAt: "2026-12-02T10:30:00Z",
      dueAt: unifiedDeadline,
      review: "changes",
      status: "Submitted",
      fileSizeBytes: 205410,
    },
    {
      submissionId: 24,
      projectId: 1,
      title: "Atlas route mapping outline",
      milestoneId: 111,
      fileName: "atlas-outline-v1.pdf",
      version: 1,
      submittedAt: "2026-11-28T12:30:00Z",
      dueAt: unifiedDeadline,
      review: "reviewed",
      status: "Submitted",
      fileSizeBytes: 106720,
    },
  ],
};
