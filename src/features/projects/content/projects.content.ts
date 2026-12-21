import {
  ArrowLeft,
  RefreshCw,
  Search,
  ChevronLeft,
  ChevronRight,
  type LucideIcon,
} from "lucide-react";
import { operations } from "@/features/dashboard/content/operations.content";
import { dashboardContent } from "@/features/dashboard/content/dashboard.content";
export interface ProjectsContent {
  title: string;
  overview: string;
  refresh: string;
  live: string;
  preview: string;
  page: string;
  navigation: string;
  icons: Record<"back" | "refresh" | "search" | "previous" | "next", LucideIcon>;
  description: string;
  columns: string[];
  search: string;
  code: string;
  submit: string;
  reset: string;
  empty: string;
  loading: string;
  error: string;
  retry: string;
  previous: string;
  next: string;
  lead: string;
  member: string;
  forbidden: string;
  missing: string;
  total: string;
}
export const projectsContent: ProjectsContent = {
  title: "Project directory",
  overview: dashboardContent.title,
  refresh: operations.text.refresh,
  live: operations.text.live,
  preview: operations.text.preview,
  page: operations.text.page,
  navigation: operations.text.recordsNavigation,
  icons: {
    back: ArrowLeft,
    refresh: RefreshCw,
    search: Search,
    previous: ChevronLeft,
    next: ChevronRight,
  },
  description: "Approved projects assigned to a supervisor.",
  columns: ["Project", "Team", "Members", "Supervisor", "Reviewed"],
  search: "Project title",
  code: "Team code",
  submit: "Search",
  reset: "Clear",
  empty: "No assigned projects match this view.",
  loading: "Loading assigned projects…",
  error: "Could not load assigned projects.",
  retry: "Retry",
  previous: "Previous",
  next: "Next",
  lead: "Team lead",
  member: "Member",
  forbidden: "You do not have permission to view assigned projects.",
  missing: "—",
  total: "Matching projects",
};
