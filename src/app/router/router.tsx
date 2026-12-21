import { AccessStatePage } from "@/features/auth/pages/AccessStatePage";
import { auditLogsContent } from "@/features/audit-logs/content/auditLogs.content";
import { lazy, Suspense } from "react";
import { TeamDetailPage } from "@/features/teams/pages/TeamDetailPage";
import { NotificationsPage } from "@/features/notifications/pages/NotificationsPage";
import { AssistantPage } from "@/features/advanced/academic-assistant/pages/AssistantPage";
import { RecommendationsPage } from "@/features/advanced/ai-matching/pages/RecommendationsPage";
import { RecommendationComparisonPage } from "@/features/advanced/ai-matching/pages/RecommendationComparisonPage";
import { AnalyticsPage } from "@/features/advanced/analytics/pages/AnalyticsPage";
import { MonitoringPage } from "@/features/advanced/anomaly-monitoring/pages/MonitoringPage";
import { ProjectsPage } from "@/features/projects/pages/ProjectsPage";
import { ProjectDetailPage } from "@/features/projects/pages/ProjectDetailPage";
import { SubmissionsPage } from "@/features/submissions/pages/SubmissionsPage";
import { ReviewHistoryPage } from "@/features/reviews/pages/ReviewHistoryPage";
import type { WorkspaceContent } from "@/components/data-table/workspace.content";
import { dashboardContent } from "@/features/dashboard/content/dashboard.content";
import { StudentPreviewPage } from "@/features/students/pages/StudentPreviewPage";
import { OperationsPage } from "@/features/dashboard/components/OperationsPage";
import { connected } from "@/lib/api/api-client";
import { workspaceRoutes, searchableRoutes } from "./workspace-routes";
import { WorkspaceView } from "@/components/data-table/WorkspaceView";
import { Navigate, Route, Routes } from "react-router-dom";
import { AuthLayout } from "../layouts/AuthLayout";
import { LoginPage } from "../../features/auth/pages/LoginPage";
import { ForgotPasswordPage } from "../../features/auth/pages/ForgotPasswordPage";
import { AdminLayout } from "../layouts/AdminLayout";
import { SupervisorLayout } from "../layouts/SupervisorLayout";
import { AdminProfilePage } from "@/features/settings/pages/AdminProfilePage";
import { ProfilePage } from "../../features/settings/pages/ProfilePage";
const DashboardPage = lazy(async () => ({
  default: (await import("@/features/dashboard/pages/DashboardPage")).DashboardPage,
}));

const AuditLogPage = lazy(async () => ({
  default: (await import("@/features/audit-logs/pages/AuditLogPage")).AuditLogPage,
}));

function workspaceElement(
  path: string,
  content: WorkspaceContent | { title: string; description: string },
) {
  if (
    path === "students" ||
    path === "supervisors" ||
    path === "proposals" ||
    path === "assignments"
  ) {
    return <OperationsPage key={path} domain={path} />;
  }
  switch (path) {
    case "teams/atlas":
      return <TeamDetailPage />;
    case "audit-logs":
      return (
        <Suspense fallback={<p role="status">{auditLogsContent.states.loading}</p>}>
          <AuditLogPage />
        </Suspense>
      );
    case "notifications":
      return <NotificationsPage />;
    case "assistant":
      return <AssistantPage />;
    case "recommendations":
      return <RecommendationsPage />;
    case "recommendations/compare":
      return <RecommendationComparisonPage />;
    case "analytics":
      return <AnalyticsPage />;
    case "monitoring":
      return <MonitoringPage />;

    case "projects":
      return <ProjectsPage />;
    case "submissions":
      return <SubmissionsPage />;
    case "reviews/atlas-design":
      return <ReviewHistoryPage />;
    case "dashboard":
      return (
        <Suspense fallback={<p role="status">{dashboardContent.work.loadingPage}</p>}>
          <DashboardPage />
        </Suspense>
      );
    default:
      if ("columns" in content) return <WorkspaceView key={path} route={path} content={content} />;
  }
  throw new Error("Workspace route has no view: " + path);
}

export function AppRouter() {
  return (
    <Routes>
      <Route path="admin" element={<AdminLayout />}>
        <Route index element={<Navigate to="dashboard" replace />} />
        <Route
          path="supervisors/olivia-bennett"
          element={
            <Navigate
              to={connected ? "/admin/supervisors" : "/admin/supervisors?detail=1"}
              replace
            />
          }
        />
        <Route path="proposals/review" element={<Navigate to="/admin/proposals" replace />} />
        {(connected ? searchableRoutes : workspaceRoutes).map(({ path, content }) => (
          <Route key={path} path={path} element={workspaceElement(path, content)} />
        ))}
        {!connected && <Route path="students/:id" element={<StudentPreviewPage />} />}
        <Route path="profile" element={<AdminProfilePage />} />
        <Route path="projects/:projectId" element={<ProjectDetailPage />} />
      </Route>
      <Route path="supervisor" element={<SupervisorLayout />}>
        <Route index element={<Navigate to="profile" replace />} />
        <Route path="profile" element={<ProfilePage role="Supervisor" />} />
      </Route>
      <Route element={<AuthLayout />}>
        <Route path="session-expired" element={<AccessStatePage state="expired" />} />
        <Route path="forbidden" element={<AccessStatePage state="forbidden" />} />
        <Route index element={<Navigate to="/login" replace />} />
        <Route path="login" element={<LoginPage />} />
        <Route path="forgot-password" element={<ForgotPasswordPage />} />
        <Route path="*" element={<AccessStatePage state="missing" />} />
      </Route>
    </Routes>
  );
}
