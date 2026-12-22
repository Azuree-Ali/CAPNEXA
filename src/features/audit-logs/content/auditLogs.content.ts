import { CheckCircle2, ClipboardList, ListFilter, RefreshCw, Shield, X } from "lucide-react";
import type { LucideIcon } from "lucide-react";
import type {
  AdminAuditLogActionsDto,
  AdminAuditLogItemDto,
  AuditCategory,
  SecurityAuditLogListItemDto,
} from "../types/audit-logs.types";

interface FilterOption {
  value: string;
  label: string;
}

export interface AuditLogContent {
  title: string;
  description: string;
  preview: string;
  categoryLabel: string;
  hint: Record<AuditCategory, string>;
  categories: Record<AuditCategory, { title: string; icon: LucideIcon }>;
  icons: Record<"refresh" | "filter" | "close" | "success", LucideIcon>;
  filters: {
    title: string;
    userId: string;
    userHint: Record<AuditCategory, string>;
    eventType: string;
    action: string;
    outcome: string;
    provider: string;
    entityType: string;
    entityId: string;
    from: string;
    to: string;
    anyOption: string;
    pageSize: string;
    apply: string;
    clear: string;
    invalidRange: string;
    eventTypes: readonly FilterOption[];
    outcomes: readonly FilterOption[];
    providers: readonly FilterOption[];
    pageSizes: readonly number[];
    actionGroups: Readonly<Record<string, string>>;
  };
  table: {
    title: string;
    timestamp: string;
    event: string;
    actor: string;
    outcome: string;
    entity: string;
    details: string;
    newest: string;
    results: (total: number) => string;
    labelDetails: (title: string, id: number) => string;
  };
  pagination: {
    label: string;
    previous: string;
    next: string;
    first: string;
    status: (page: number, total: number) => string;
  };
  states: {
    refresh: string;
    retry: string;
    loading: string;
    loadingActions: string;
    actionsError: string;
    noActions: string;
    error: string;
    forbidden: string;
    unavailable: Record<AuditCategory, string>;
    empty: string;
    noMatches: string;
    outsidePage: string;
    detailMissing: string;
  };
  detail: {
    title: string;
    close: string;
    id: string;
    actorId: string;
    targetId: string;
    maskedIdentifier: string;
    ipAddress: string;
    resourceType: string;
    resourceId: string;
    reason: string;
    description: string;
    missingValue: string;
  };
  fixtures: {
    security: readonly SecurityAuditLogListItemDto[];
    activity: readonly AdminAuditLogItemDto[];
    actions: AdminAuditLogActionsDto;
  };
}

const demoEvents = [
  {
    eventType: "LoginFailed",
    outcome: "Failure",
    reasonCode: "invalid_credentials",
    provider: "Password",
    actorUserId: null,
    maskedIdentifier: "m***@example.edu",
  },
  {
    eventType: "LoginSucceeded",
    outcome: "Success",
    reasonCode: null,
    provider: "Password",
    actorUserId: "user-014",
    maskedIdentifier: "m***@example.edu",
  },
  {
    eventType: "UnauthorizedResourceAccess",
    outcome: "Failure",
    reasonCode: "role_authorization_failed",
    provider: null,
    actorUserId: "user-027",
    maskedIdentifier: null,
  },
  {
    eventType: "GoogleLoginSucceeded",
    outcome: "Success",
    reasonCode: null,
    provider: "Google",
    actorUserId: "user-083",
    maskedIdentifier: "l***@example.edu",
  },
  {
    eventType: "EmailConfirmationSucceeded",
    outcome: "Success",
    reasonCode: null,
    provider: null,
    actorUserId: "user-039",
    maskedIdentifier: "s***@example.edu",
  },
  {
    eventType: "GitHubLoginFailed",
    outcome: "Failure",
    reasonCode: "remote_failure",
    provider: "GitHub",
    actorUserId: null,
    maskedIdentifier: null,
  },
] satisfies readonly Pick<
  SecurityAuditLogListItemDto,
  "eventType" | "outcome" | "reasonCode" | "provider" | "actorUserId" | "maskedIdentifier"
>[];

const demoActivity = [
  {
    action: "SupervisorAssigned",
    entityType: "Project",
    entityId: "42",
    userId: "admin-001",
    actorName: "Maya Hassan",
    description: "Supervisor assigned to project.",
  },
  {
    action: "ProjectProposalSubmitted",
    entityType: "Project",
    entityId: "43",
    userId: "user-083",
    actorName: "Lina Ibrahim",
    description: "Project proposal submitted for review.",
  },
  {
    action: "StudentActivated",
    entityType: "ApplicationUser",
    entityId: "user-039",
    userId: "admin-002",
    actorName: "Omar Salem",
    description: "Student account activated.",
  },
  {
    action: "TeamCreated",
    entityType: "Team",
    entityId: "11",
    userId: "user-075",
    actorName: "Nour Amin",
    description: "Team created.",
  },
  {
    action: "SupervisorCapacityUpdated",
    entityType: "Supervisor",
    entityId: "7",
    userId: "admin-001",
    actorName: "Maya Hassan",
    description: "Supervisor maximum project capacity updated.",
  },
  {
    action: "StudentProfileUpdated",
    entityType: "ApplicationUser",
    entityId: "user-027",
    userId: "user-027",
    actorName: "Adel Khalil",
    description: "Student profile updated.",
  },
] satisfies readonly Omit<AdminAuditLogItemDto, "id" | "createdAt">[];

const demoGroups: Record<string, readonly string[]> = {
  Admin: [
    "StudentActivated",
    "StudentDeactivated",
    "ProposalApproved",
    "ProposalRejected",
    "SupervisorCapacityUpdated",
    "SupervisorAssigned",
    "SupervisorReassigned",
  ],
  StudentAccount: [
    "StudentProfileUpdated",
    "PasswordChanged",
    "AcademicProfileCompleted",
    "EmailChangeRequested",
    "EmailChanged",
  ],
  TeamsAndProposals: [
    "TeamCreated",
    "TeamJoined",
    "TeamLeft",
    "ProjectProposalCreated",
    "ProjectProposalUpdated",
    "ProjectProposalSubmitted",
  ],
};

const noon = Date.UTC(2026, 10, 30, 9, 35);
const recordedAt = (index: number) => new Date(noon - index * 67 * 60_000).toISOString();

export const auditLogsContent: AuditLogContent = {
  title: "Audit logs",
  description: "Review security events and administrative or user activity across CAPNEXA.",
  preview: "Preview mode · Demonstration data",
  categoryLabel: "Audit log categories",
  hint: {
    security:
      "Track access attempts by outcome, provider or user. User ID matches the actor or target.",
    activity:
      "Trace changes by action, record or actor. Use the entity ID to follow a single record.",
  },
  categories: {
    security: { title: "Security logs", icon: Shield },
    activity: { title: "Activity logs", icon: ClipboardList },
  },
  icons: { refresh: RefreshCw, filter: ListFilter, close: X, success: CheckCircle2 },
  filters: {
    title: "Filter records",
    userId: "User ID",
    userHint: { security: "Exact actor or target ID", activity: "Exact actor ID" },
    eventType: "Event type",
    action: "Action",
    outcome: "Outcome",
    provider: "Provider",
    entityType: "Entity type",
    entityId: "Entity ID",
    from: "From date (UTC)",
    to: "To date (UTC)",
    anyOption: "Any",
    pageSize: "Rows per page",
    apply: "Apply filters",
    clear: "Clear filters",
    invalidRange: "The end date must be on or after the start date.",
    eventTypes: [
      { value: "AccountRegistered", label: "Account registered" },
      { value: "EmailConfirmationSucceeded", label: "Email confirmation succeeded" },
      { value: "EmailConfirmationFailed", label: "Email confirmation failed" },
      { value: "LoginSucceeded", label: "Sign-in succeeded" },
      { value: "LoginFailed", label: "Sign-in failed" },
      { value: "DisabledAccountLoginAttempt", label: "Disabled account sign-in attempt" },
      { value: "GoogleLoginSucceeded", label: "Google sign-in succeeded" },
      { value: "GoogleLoginFailed", label: "Google sign-in failed" },
      { value: "GitHubLoginSucceeded", label: "GitHub sign-in succeeded" },
      { value: "GitHubLoginFailed", label: "GitHub sign-in failed" },
      { value: "TokenRefreshFailed", label: "Token refresh failed" },
      { value: "UnauthorizedResourceAccess", label: "Unauthorized resource access" },
      { value: "PasswordChangeFailed", label: "Password change failed" },
      { value: "EmailChangeConfirmationFailed", label: "Email change confirmation failed" },
    ],
    outcomes: [
      { value: "Success", label: "Success" },
      { value: "Failure", label: "Failure" },
    ],
    providers: [
      { value: "Password", label: "Password" },
      { value: "Google", label: "Google" },
      { value: "GitHub", label: "GitHub" },
    ],
    pageSizes: [10, 20, 50, 100],
    actionGroups: {
      Admin: "Administration",
      StudentAccount: "Student account",
      TeamsAndProposals: "Teams and proposals",
    },
  },
  table: {
    title: "Records",
    timestamp: "Time (UTC)",
    event: "Event",
    actor: "Actor",
    outcome: "Outcome",
    entity: "Entity",
    details: "Details",
    newest: "Newest first",
    results: (total) => total + (total === 1 ? " record" : " records"),
    labelDetails: (title, id) => "View details for " + title + ", record " + id,
  },
  pagination: {
    label: "Audit log pagination",
    previous: "Previous",
    next: "Next",
    first: "Go to first page",
    status: (page, total) => "Page " + page + " of " + total,
  },
  states: {
    refresh: "Refresh",
    retry: "Retry",
    loading: "Loading audit records…",
    loadingActions: "Loading available actions…",
    actionsError: "The action filter is temporarily unavailable.",
    noActions: "No action filters are available.",
    error: "Could not load audit data. Try again.",
    forbidden: "This account does not have permission to view these audit records.",
    unavailable: {
      security: "Security logs are unavailable on this server revision.",
      activity: "Activity logs are unavailable on this server revision.",
    },
    empty: "No audit records have been recorded yet.",
    noMatches: "No audit records match these filters.",
    outsidePage: "This page is no longer available.",
    detailMissing: "This activity record could not be found.",
  },
  detail: {
    title: "Record details",
    close: "Close details",
    id: "Record ID",
    actorId: "Actor user ID",
    targetId: "Target user ID",
    maskedIdentifier: "Masked identifier",
    ipAddress: "IP address",
    resourceType: "Resource type",
    resourceId: "Resource ID",
    reason: "Reason code",
    description: "Description",
    missingValue: "—",
  },
  fixtures: {
    security: Array.from({ length: 27 }, (_, index) => {
      const event = demoEvents[index % demoEvents.length];
      const resource = event.eventType === "UnauthorizedResourceAccess";
      return {
        id: 1327 - index,
        createdAtUtc: recordedAt(index),
        ...event,
        targetUserId: event.eventType === "LoginFailed" ? "user-014" : null,
        ipAddress: "192.0.2." + (21 + (index % 7)),
        resourceType: resource ? "Endpoint" : null,
        resourceId: resource ? "/api/Admin/Students" : null,
      };
    }),
    activity: Array.from({ length: 24 }, (_, index) => ({
      ...demoActivity[index % demoActivity.length],
      id: 824 - index,
      createdAt: recordedAt(index),
    })),
    actions: {
      actions: Object.entries(demoGroups).flatMap(([group, actions]) =>
        actions.map((action) => ({ action, group })),
      ),
    },
  },
};
