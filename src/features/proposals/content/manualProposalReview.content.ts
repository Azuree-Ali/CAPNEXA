import { Archive, Check, CircleSlash, GitCompareArrows, X, type LucideIcon } from "lucide-react";
import type { RejectionReason, ProposalDecision } from "../types/proposals.types";
import type { ProposalComparisonItemDto, ProposalComparisonStatus } from "../types/proposals.types";

export interface ManualProposalReviewContent {
  archiveIcon: LucideIcon;
  comparisonIcon: LucideIcon;
  archiveTitle: string;
  archiveHelp: string;
  demo: string;
  searchLabel: string;
  searchButton: string;
  yearLabel: string;
  allYears: string;
  statusLabel: string;
  allStatuses: string;
  statuses: Record<ProposalComparisonStatus, string>;
  loading: string;
  unavailable: string;
  error: string;
  forbidden: string;
  retry: string;
  noMatches: string;
  missingHistory: string;
  partialHistory: string;
  historical: string;
  currentProject: string;
  competingProposal: string;
  compare: string;
  remove: string;
  comparisonTitle: string;
  comparisonHelp: string;
  noSelection: string;
  currentProposal: string;
  reference: string;
  noDescription: string;
  previous: string;
  next: string;
  page: string;
  pagination: string;
  decisionTitle: string;
  selectedReferences: string;
  actionIcons: Record<ProposalDecision, LucideIcon>;
  closeIcon: LucideIcon;
  approve: string;
  reject: string;
  approvalDescription: string;
  rejectionDescription: string;
  archiveReviewed: string;
  archiveNotReviewed: string;
  rejectionReasonLabel: string;
  selectReason: string;
  rejectionReasons: Record<RejectionReason, string>;
  additionalNotes: string;
  optionalNote: string;
  requiredNotes: string;
  notesLimit: string;
  confirm: string;
  cancel: string;
  close: string;
  saving: string;
  saveError: string;
  previewYear: number;
  previewItems: readonly ProposalComparisonItemDto[];
}

export const manualProposalReview: ManualProposalReviewContent = {
  archiveIcon: Archive,
  comparisonIcon: GitCompareArrows,
  archiveTitle: "Project archive",
  archiveHelp:
    "Search titles and descriptions from the current academic year and the previous three years.",
  demo: "Demonstration archive · These projects are fictional.",
  searchLabel: "Archive keywords",
  searchButton: "Search archive",
  yearLabel: "Archive academic year",
  allYears: "All four years",
  statusLabel: "Archive status",
  allStatuses: "All eligible statuses",
  statuses: { Approved: "Approved", PendingReview: "Pending review" },
  loading: "Searching the project archive…",
  unavailable:
    "The project archive is unavailable on this server or its academic year is not configured.",
  error: "The project archive could not be loaded.",
  forbidden: "Your account does not have access to this archive.",
  retry: "Retry archive search",
  noMatches:
    "No candidates matched this search. Try other keywords; an empty result does not establish originality.",
  missingHistory: "The archive contains no classified historical projects for these three years.",
  partialHistory: "Historical projects are missing for these years",
  historical: "Historical project",
  currentProject: "Current-year approved project",
  competingProposal: "Current-year competing proposal",
  compare: "Compare",
  remove: "Remove",
  comparisonTitle: "Manual comparison",
  comparisonHelp:
    "Read the scope, objectives and differences where the descriptions provide them. A keyword match alone does not establish duplication.",
  noSelection: "Select an archive result to compare it with this proposal.",
  currentProposal: "Proposal under review",
  reference: "Project #",
  noDescription: "No description recorded.",
  previous: "Previous",
  next: "Next",
  page: "Page",
  pagination: "Archive result pages",
  decisionTitle: "Review decision",
  selectedReferences: "Similar archive projects",
  actionIcons: { approve: Check, reject: CircleSlash },
  closeIcon: X,
  approve: "Approve proposal",
  reject: "Reject proposal",
  approvalDescription: "Approve this proposal and make it available for supervisor assignment.",
  rejectionDescription: "Record the reason for rejecting this proposal.",
  archiveReviewed: "Archive search or comparison completed in this session.",
  archiveNotReviewed: "No archive search or comparison completed in this session.",
  rejectionReasonLabel: "Rejection reason",
  selectReason: "Select a rejection reason",
  rejectionReasons: {
    historicalDuplicate: "Duplicate of a project from the previous 3 academic years",
    currentDuplicate: "Duplicate of another team's proposal this year",
    unclear: "Unclear scope or weak technical objectives",
    departmentStandards: "Not aligned with department capstone standards",
    complexity: "Insufficient technical complexity",
    other: "Other (specify below)",
  },
  additionalNotes: "Additional notes",
  optionalNote: "Optional note",
  requiredNotes: "Enter additional notes to explain your reason.",
  notesLimit: "Shorten your notes or remove references to fit the 2,000-character decision reason.",
  confirm: "Confirm change",
  cancel: "Cancel",
  close: "Close dialog",
  saving: "Saving decision…",
  saveError: "The decision could not be saved. Review your notes and try again.",
  previewYear: 2026,
  previewItems: [
    {
      projectId: 101,
      title: "Library Catalogue Explorer",
      description:
        "Catalogue search by title and author, with availability filters for campus libraries.",
      academicYear: "2025-2026",
      status: "Approved",
    },
    {
      projectId: 102,
      title: "Accessible Library Routes",
      description:
        "Indoor wayfinding for visitors with low vision. The project focuses on floor layouts and accessible entrances.",
      academicYear: "2024-2025",
      status: "Approved",
    },
    {
      projectId: 103,
      title: "Campus Transport Planner",
      description: "Route and departure planning for university shuttle passengers.",
      academicYear: "2023-2024",
      status: "Approved",
    },
    {
      projectId: 104,
      title: "Legacy Library Index",
      description: "Catalogue lookup for library staff.",
      academicYear: "2022-2023",
      status: "Approved",
    },
  ],
};
