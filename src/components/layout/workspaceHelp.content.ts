import { BookOpen, ArrowRight, X, type LucideIcon } from "lucide-react";
export interface WorkspaceGuide {
  title: string;
  steps: readonly [string, string, string];
  action?: { label: string; to: string };
}
export interface WorkspaceHelpContent {
  label: string;
  icons: Record<"guide" | "close" | "next", LucideIcon>;
  preview: string;
  search: string;
  guides: Record<string, WorkspaceGuide>;
  supervisor: WorkspaceGuide;
  supervisorLive: WorkspaceGuide;
  fallback: WorkspaceGuide;
}
export const workspaceHelp: WorkspaceHelpContent = {
  label: "Workspace guide",
  icons: { guide: BookOpen, close: X, next: ArrowRight },
  preview: "Preview uses fictional records. Changes do not reach the university server.",
  search: "Use Ctrl + K or ⌘ + K to find a page after closing this guide.",
  guides: {
    dashboard: {
      title: "How to read the overview",
      steps: [
        "Students and Supervisors count all accounts. Projects counts only approved projects with a supervisor.",
        "Open Pending approvals to review a proposal. Approval moves the team to Ready for assignment.",
        "Check available slots before assigning a supervisor. Refresh the overview to see the latest totals.",
      ],
      action: { label: "Go to proposal review", to: "/admin/proposals" },
    },
    students: {
      title: "Find a student",
      steps: [
        "Search by name, student number or email.",
        "Use account status to check access. An active account does not imply team membership.",
        "Open the student record to check the team and project before changing account access.",
      ],
      action: { label: "Browse assigned projects", to: "/admin/projects" },
    },
    supervisors: {
      title: "Check supervision capacity",
      steps: [
        "Filter by active status and available capacity to find eligible supervisors.",
        "The first number shows assigned projects. The second is the maximum allowed.",
        "Open a supervisor to review assignments. The maximum cannot be lower than the assigned count.",
      ],
      action: { label: "View teams awaiting assignment", to: "/admin/assignments" },
    },
    projects: {
      title: "Find an assigned project",
      steps: [
        "Only approved projects with a supervisor appear here.",
        "Search by project title or team code. Clear both fields to see all results.",
        "Open a project and select a team member or supervisor to see their profile.",
      ],
      action: { label: "Check unassigned projects", to: "/admin/assignments" },
    },
    proposals: {
      title: "Review a proposal",
      steps: [
        "Open a pending proposal and read the description and team details.",
        "Search the archive for similar work and compare the scope before deciding.",
        "Give a reason for rejection. After approval, assign a supervisor to include the project in Projects.",
      ],
      action: { label: "View the assignment queue", to: "/admin/assignments" },
    },
    assignments: {
      title: "Assign a supervisor",
      steps: [
        "Select an approved team awaiting assignment.",
        "Choose an active supervisor with an available slot. Check the name and workload before confirming.",
        "After confirmation, look for the team in Projects.",
      ],
      action: { label: "Check supervisor capacity", to: "/admin/supervisors" },
    },
    submissions: {
      title: "Inspect a submission",
      steps: [
        "Find a team, document or supervisor. Choose a review status to narrow the list.",
        "Each document appears once. Open its title to compare earlier uploads and review decisions.",
        "Open Review history where available to read previous feedback. This view is read-only.",
      ],
    },
    "audit-logs": {
      title: "Trace an event",
      steps: [
        "Choose Security logs for sign-ins or Activity logs for changes to records.",
        "Narrow the date range and apply the relevant filters.",
        "Open an event to inspect its details. An unavailable log does not mean no events occurred.",
      ],
    },
    profile: {
      title: "Manage your admin account",
      steps: [
        "Save changes to your name in Personal information.",
        "An email change requires confirmation before the new address takes effect.",
        "After a successful password change, sign in again with the new password.",
      ],
    },
  },
  supervisor: {
    title: "Set up your faculty profile",
    steps: [
      "Review your university details in Personal information.",
      "Check your office hours and research interests.",
      "Save your changes before leaving the page.",
    ],
  },
  supervisorLive: {
    title: "Check your faculty account",
    steps: [
      "Review the name and email linked to your university account.",
      "Check that your account has the Supervisor role.",
      "Contact university IT if your details or access are incorrect.",
    ],
  },
  fallback: {
    title: "Navigate the workspace",
    steps: [
      "Open the sidebar to choose a directory.",
      "Use search to find a workspace page.",
      "Open your profile to check the signed-in account.",
    ],
  },
};
