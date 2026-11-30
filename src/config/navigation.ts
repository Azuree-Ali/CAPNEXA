import {
  PanelsTopLeft,
  FolderKanban,
  ClipboardCheck,
  IdCard,
  Network,
  Presentation,
  ClipboardList,
  CalendarRange,
  FileText,
  CircleCheck,
  ChartNoAxesCombined,
  ScrollText,
  Settings,
  UserRound,
  ScanSearch,
  Bell,
} from "lucide-react";
import type { LucideIcon } from "lucide-react";
export type PortalRole = "Admin" | "Supervisor";
export interface NavigationItem {
  label: string;
  path: string;
  icon: LucideIcon;
  available?: boolean;
  badge?: number;
}
export interface NavigationGroup {
  label?: string;
  items: NavigationItem[];
}
export interface PortalIdentity {
  name: string;
  initials: string;
  title: string;
}
// These identities and counts are visual fixtures only, never authentication data.
export const previewIdentity: Record<PortalRole, PortalIdentity> = {
  Admin: { name: "Dr. Omar Hassan", initials: "OH", title: "System Administrator" },
  Supervisor: { name: "Dr. Olivia Bennett", initials: "OB", title: "Faculty Supervisor" },
};
export const navigation: Record<PortalRole, NavigationGroup[]> = {
  Admin: [
    { items: [{ label: "Overview", path: "dashboard", available: true, icon: PanelsTopLeft }] },
    {
      label: "ACADEMIC MANAGEMENT",
      items: [
        { label: "Students", path: "students", available: true, icon: IdCard },
        { label: "Supervisors", path: "supervisors", available: true, icon: Presentation },
        { label: "Projects", path: "projects", available: true, icon: FolderKanban },
        { label: "Proposals", path: "proposals", available: true, icon: ClipboardCheck },
        { label: "Assignments", path: "assignments", available: true, icon: Network },
        { label: "Milestones", path: "milestones", available: true, icon: CalendarRange },
      ],
    },
    {
      label: "OPERATIONS",
      items: [
        { label: "Submissions", path: "submissions", available: true, icon: FileText },
        { label: "Evaluations", path: "evaluations", available: true, icon: CircleCheck },
        { label: "Reports", path: "reports", available: true, icon: ChartNoAxesCombined },
      ],
    },
    {
      label: "ADMINISTRATION",
      items: [
        { label: "Audit Logs", path: "audit-logs", available: true, icon: ScrollText },
        { label: "Settings", path: "settings", available: true, icon: Settings },
        { label: "Profile", path: "profile", available: true, icon: UserRound },
      ],
    },
  ],
  Supervisor: [
    {
      items: [
        { label: "Dashboard", path: "dashboard", icon: PanelsTopLeft },
        { label: "My Projects", path: "projects", icon: FolderKanban },
        { label: "Submissions", path: "submissions", icon: FileText },
        { label: "Reviews", path: "reviews", icon: ClipboardList, badge: 2 },
        { label: "Evaluations", path: "evaluations", icon: CircleCheck },
        { label: "Similarity Reports", path: "similarity", icon: ScanSearch },
        { label: "Notifications", path: "notifications", icon: Bell },
        { label: "Profile", path: "profile", icon: UserRound, available: true },
      ],
    },
  ],
};
