import { navigation } from "@/config/navigation";
import { assignmentsRouteSegment } from "@/config/navigation";
import { dashboardContent } from "@/features/dashboard/content/dashboard.content";
import { studentsContent } from "@/features/students/content/students.content";
import { supervisorsContent } from "@/features/supervisors/content/supervisors.content";
import { projectsContent } from "@/features/projects/content/projects.content";
import { proposalsContent } from "@/features/proposals/content/proposals.content";
import { assignmentsContent } from "@/features/assignments/content/assignments.content";
import { teamsAtlasContent } from "@/features/teams/content/teamsAtlas.content";
import { submissionsContent } from "@/features/submissions/content/submissions.content";
import { reviewsAtlasDesignContent } from "@/features/reviews/content/reviewsAtlasDesign.content";
import { notificationsContent } from "@/features/notifications/content/notifications.content";
import { auditLogsContent } from "@/features/audit-logs/content/auditLogs.content";
import { recommendationsContent } from "@/features/advanced/ai-matching/content/recommendations.content";
import { recommendationsCompareContent } from "@/features/advanced/ai-matching/content/recommendationsCompare.content";
import { assistantContent } from "@/features/advanced/academic-assistant/content/assistant.content";
import { monitoringContent } from "@/features/advanced/anomaly-monitoring/content/monitoring.content";
import { analyticsContent } from "@/features/advanced/analytics/content/analytics.content";
export const workspaceRoutes = [
  { path: "dashboard", content: dashboardContent },
  { path: "students", content: studentsContent },
  { path: "supervisors", content: supervisorsContent },
  { path: "projects", content: projectsContent },
  { path: "proposals", content: proposalsContent },
  { path: assignmentsRouteSegment, content: assignmentsContent },
  { path: "teams/atlas", content: teamsAtlasContent },
  { path: "submissions", content: submissionsContent },
  { path: "reviews/atlas-design", content: reviewsAtlasDesignContent },
  { path: "notifications", content: notificationsContent },
  { path: "audit-logs", content: auditLogsContent },
  { path: "recommendations", content: recommendationsContent },
  { path: "recommendations/compare", content: recommendationsCompareContent },
  { path: "assistant", content: assistantContent },
  { path: "monitoring", content: monitoringContent },
  { path: "analytics", content: analyticsContent },
];

const paths = new Set(navigation.Admin.flatMap((group) => group.items.map((item) => item.path)));
export const searchableRoutes = workspaceRoutes.filter((route) => paths.has(route.path));
