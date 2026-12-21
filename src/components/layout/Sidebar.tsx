import { useOverview } from "@/features/dashboard/hooks/overview";
import { dashboardContent } from "@/features/dashboard/content/dashboard.content";
import { portalCopy as copy } from "./portal.content";
import { setSession } from "@/lib/api/api-client";
import { NavLink, useNavigate } from "react-router-dom";
import { X, LogOut } from "lucide-react";
import { BrandLogo } from "../branding/BrandLogo";
import { navigation } from "../../config/navigation";
import type { PortalIdentity, PortalRole } from "../../config/navigation";
import { UserIdentity } from "./UserIdentity";
export function Sidebar({
  role,
  user,
  onClose,
}: {
  role: PortalRole;
  user: PortalIdentity;
  onClose?: () => void;
}) {
  const overview = useOverview();
  const navigate = useNavigate();
  function logout() {
    setSession(null);
    // BACKEND: Invalidate the authenticated server session and clear the user/query
    // cache through the real auth service. This preview has no auth token or session.
    // Remove only CAPNEXA preview data, never clear unrelated browser storage.
    try {
      sessionStorage.removeItem("capnexa:profile-preview:v1:Admin");
      sessionStorage.removeItem("capnexa:profile-preview:v1:Supervisor");
    } catch {
      /* Navigation still works when browser storage is blocked. */
    }
    onClose?.();
    navigate("/login", { replace: true });
  }
  const base = role === "Admin" ? "/admin" : "/supervisor";
  return (
    <>
      <div className="portal-brand-row">
        <div>
          <BrandLogo variant="compact" />
        </div>
        {onClose ? (
          <button
            className="portal-icon portal-close"
            onClick={onClose}
            aria-label={copy.closeNavigation}
          >
            <X size={20} />
          </button>
        ) : null}
      </div>
      <nav className="portal-nav" aria-label={`${role} ${copy.navigation}`}>
        {navigation[role].map((group, index) => (
          <div className="portal-nav-group" key={group.label ?? index}>
            {group.label ? <p className="portal-group-label">{group.label}</p> : null}
            {group.items.map(({ label, path, icon: Icon }) => {
              const metric =
                role === "Admin"
                  ? dashboardContent.metrics.find((item) => item.id === path)
                  : undefined;
              const queue =
                role === "Admin" && (path === "proposals" || path === "assignments")
                  ? path
                  : undefined;
              const key = metric?.id ?? queue;
              const result = key ? overview[key] : undefined;
              const count = typeof result === "object" ? result.totalCount : undefined;
              const hint =
                count === undefined
                  ? undefined
                  : queue
                    ? dashboardContent.work.queues[queue].count(count)
                    : metric?.label + " · " + count;
              return (
                <NavLink
                  key={path}
                  aria-description={hint}
                  to={`${base}/${path}`}
                  onClick={onClose}
                  className={({ isActive }) => `portal-nav-item${isActive ? " is-active" : ""}`}
                >
                  <span className="portal-nav-icon" aria-hidden="true">
                    <Icon size={18} strokeWidth={1.8} />
                  </span>
                  <span>{label}</span>
                  {count !== undefined && (
                    <span aria-hidden="true" title={hint} className="portal-count">
                      {count.toLocaleString("en")}
                    </span>
                  )}
                </NavLink>
              );
            })}
          </div>
        ))}
      </nav>
      <div className="portal-sidebar-user">
        <UserIdentity user={user} />
        <button
          type="button"
          className="portal-icon portal-logout"
          onClick={logout}
          aria-label={copy.logout}
          title={copy.logout}
        >
          <LogOut size={20} />
        </button>
      </div>
    </>
  );
}
