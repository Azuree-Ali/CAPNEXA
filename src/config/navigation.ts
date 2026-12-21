import { connected } from "@/lib/api/api-client";
import {
  PanelsTopLeft,
  FileText,
  FolderKanban,
  ClipboardCheck,
  IdCard,
  Network,
  Presentation,
  ScrollText,
  UserRound,
} from "lucide-react";
import type { LucideIcon } from "lucide-react";
export type PortalRole = "Admin" | "Supervisor";
export interface NavigationItem {
  label: string;
  path: string;
  icon: LucideIcon;
  available: true;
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
// These identities are visual fixtures only, never authentication data.
export const previewIdentity: Record<PortalRole, PortalIdentity> = {
  Admin: { name: "Dr. Omar Hassan", initials: "OH", title: "System Administrator" },
  Supervisor: { name: "Dr. Olivia Bennett", initials: "OB", title: "Faculty Supervisor" },
};
export const assignmentsRouteSegment = "assignments";
export const adminAssignmentsPath = "/admin/" + assignmentsRouteSegment;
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
        { label: "Assignments", path: assignmentsRouteSegment, available: true, icon: Network },
      ],
    },
    ...(connected
      ? []
      : [
          {
            label: "OPERATIONS",
            items: [
              {
                label: "Submissions",
                path: "submissions",
                icon: FileText,
                available: true as const,
              },
            ],
          },
        ]),
    {
      label: "ADMINISTRATION",
      items: [
        { label: "Audit Logs", path: "audit-logs", available: true, icon: ScrollText },
        { label: "Profile", path: "profile", available: true, icon: UserRound },
      ],
    },
  ],
  Supervisor: [
    { items: [{ label: "Profile", path: "profile", icon: UserRound, available: true }] },
  ],
};
