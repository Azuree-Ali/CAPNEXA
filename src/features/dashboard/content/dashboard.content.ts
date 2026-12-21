import {
  UsersRound,
  RefreshCw,
  Landmark,
  ArrowRight,
  ArrowUpRight,
  ClipboardCheck,
  Download,
  Folder,
  GraduationCap,
  Network,
  ScrollText,
} from "lucide-react";
import type { LucideIcon } from "lucide-react";

export type DashboardQueue = "proposals" | "assignments";

export interface DashboardQueueLink {
  title: string;
  description: string;
  route: string;
  action: string;
  icon: LucideIcon;
}

export interface DashboardContent {
  title: string;
  documentTitle: string;
  description: string;
  cohort: string;
  snapshotTitle: string;
  liveContext: string;
  campusImage: string;
  preview: string;
  live: string;
  export: string;
  exportFilename: string;
  metricColumn: string;
  valueColumn: string;
  missingField: string;
  work: {
    title: string;
    queues: Record<
      DashboardQueue,
      DashboardQueueLink & {
        empty: string;
        count: (total: number) => string;
      }
    >;
    audit: DashboardQueueLink;
    loading: string;
    loadingPage: string;
    error: string;
    retry: (title: string) => string;
  };
  metrics: readonly {
    id: "students" | "projects" | "supervisors";
    label: string;
    detail: string;
    route: string;
    icon: LucideIcon;
  }[];
  icons: Record<"export" | "external" | "arrow" | "refresh" | "campus", LucideIcon>;
  refresh: string;
  loading: string;
  unavailable: string;
  awaiting: { title: string; description: string; empty: string };
  approvals: { title: string; empty: string; description: string };
  partial: (shown: number, total: number) => string;
  slots: (assigned: number, capacity: number, available: number) => string;
  allocation: {
    title: string;
    description: string;
    empty: string;
    link: string;
    route: string;
    available: string;
    assigned: string;
  };
}

export const dashboardContent: DashboardContent = {
  title: "Academic overview",
  documentTitle: "Academic overview | CAPNEXA",
  description: "Review proposals, assign supervisors and check available capacity.",
  cohort: "Directory totals",
  snapshotTitle: "Cohort snapshot",
  liveContext: "Administration workspace",
  campusImage: "/branding/campus.svg",
  preview: "Preview data",
  live: "Connected",
  export: "Export preview",
  exportFilename: "capnexa-preview-overview.csv",
  metricColumn: "Metric",
  valueColumn: "Count",
  missingField: "Unavailable",
  work: {
    title: "Operational priorities",
    queues: {
      proposals: {
        title: "Proposal review",
        description: "Assess pending team submissions.",
        route: "/admin/proposals",
        action: "Review proposals",
        icon: ClipboardCheck,
        empty: "No proposals awaiting review",
        count: (total) =>
          total.toLocaleString("en") +
          (total === 1 ? " proposal awaiting review" : " proposals awaiting review"),
      },
      assignments: {
        title: "Supervisor assignment",
        description: "Match approved teams with faculty.",
        route: "/admin/assignments",
        action: "Open assignment queue",
        icon: Network,
        empty: "No approved projects awaiting assignment",
        count: (total) =>
          total.toLocaleString("en") +
          (total === 1 ? " project awaiting assignment" : " projects awaiting assignment"),
      },
    },
    audit: {
      title: "Audit trails",
      description: "Check sign-ins and administrative changes.",
      route: "/admin/audit-logs",
      action: "View audit logs",
      icon: ScrollText,
    },
    loading: "Loading queue…",
    loadingPage: "Loading the academic overview…",
    error: "Queue count unavailable",
    retry: (title) => "Retry " + title,
  },
  metrics: [
    {
      id: "students",
      label: "Students",
      detail: "All student records",
      route: "/admin/students",
      icon: UsersRound,
    },
    {
      id: "supervisors",
      label: "Supervisors",
      detail: "All faculty records",
      route: "/admin/supervisors",
      icon: GraduationCap,
    },
    {
      id: "projects",
      label: "Projects",
      detail: "Approved and assigned",
      route: "/admin/projects",
      icon: Folder,
    },
  ],
  icons: {
    export: Download,
    external: ArrowUpRight,
    arrow: ArrowRight,
    refresh: RefreshCw,
    campus: Landmark,
  },
  refresh: "Refresh overview",
  loading: "Loading…",
  unavailable: "Count unavailable",
  awaiting: {
    title: "Ready for assignment",
    description: "Approved teams waiting for a supervisor.",
    empty: "All approved teams have supervisors.",
  },
  approvals: {
    title: "Pending approvals",
    description: "Open a proposal to review its team and submission.",
    empty: "All proposals have been reviewed.",
  },
  partial: (shown, total) => "Showing the first " + shown + " of " + total,
  slots: (assigned, capacity, available) =>
    assigned + " of " + capacity + " slots filled · " + available + " available",
  allocation: {
    title: "Supervision capacity",
    description: "Active supervisors",
    empty: "No active supervisors in this selection.",
    link: "All supervisors",
    route: "/admin/supervisors",
    available: "available",
    assigned: "Assigned projects",
  },
};
