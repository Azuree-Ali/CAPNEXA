import { WorkspaceContext, type WorkspaceHistory } from "./workspaceHistory";
import { useWorkspacePosition } from "./useWorkspacePosition";
import { connected, currentUser, adminName, subscribeSession } from "@/lib/api/api-client";
import { SiteFooter } from "./SiteFooter";
import { branding } from "../branding/branding.content";
import { useSyncExternalStore, useEffect, useRef, useState } from "react";
import type { ReactNode } from "react";
import { WorkspaceHelp } from "./WorkspaceHelp";
import { Sidebar } from "./Sidebar";
import { Topbar } from "./Topbar";
import { previewIdentity } from "../../config/navigation";
import type { PortalRole } from "../../config/navigation";
import "../../styles/portal.css";
import { portalCopy as copy } from "./portal.content";
export function DashboardShell({ role, children }: { role: PortalRole; children: ReactNode }) {
  useWorkspacePosition();
  const [views] = useState<WorkspaceHistory>(() => ({ directory: new Map(), audit: new Map() }));
  const drawer = useRef<HTMLDialogElement>(null);
  const privacy = useRef<HTMLDialogElement>(null);
  const help = useRef<HTMLDialogElement>(null);
  const menuButton = useRef<HTMLElement | null>(null);
  const [drawerOpen, setDrawerOpen] = useState(false);
  const name = useSyncExternalStore(subscribeSession, adminName);
  const identity = role === "Admin" ? name : currentUser();
  const user = identity
    ? {
        name: [identity.firstName, identity.lastName].join(" "),
        initials: (identity.firstName[0] ?? "") + (identity.lastName[0] ?? ""),
        title: connected ? role : previewIdentity[role].title,
      }
    : previewIdentity[role];
  function closeDrawer() {
    drawer.current?.close();
  }
  function openDrawer() {
    menuButton.current = document.activeElement as HTMLElement;
    drawer.current?.showModal();
    setDrawerOpen(true);
  }
  useEffect(() => {
    const media = window.matchMedia("(min-width: 1024px)");
    const close = () => {
      if (media.matches) drawer.current?.close();
    };
    media.addEventListener("change", close);
    return () => media.removeEventListener("change", close);
  }, []);
  useEffect(() => {
    if (!drawerOpen) return;
    const previous = document.body.style.overflow;
    document.body.style.overflow = "hidden";
    return () => {
      document.body.style.overflow = previous;
    };
  }, [drawerOpen]);
  return (
    <div className="portal-shell" data-portal-role={role}>
      <a className="portal-skip" href="#portal-main">
        {copy.skip}
      </a>
      <aside className="portal-sidebar">
        <Sidebar role={role} user={user} />
      </aside>
      <dialog
        ref={drawer}
        className="portal-drawer"
        aria-label={`${role} ${copy.navigation}`}
        onClick={(e) => {
          if (e.target === e.currentTarget) closeDrawer();
        }}
        onClose={() => {
          setDrawerOpen(false);
          menuButton.current?.focus();
        }}
      >
        <div className="portal-drawer-inner">
          <Sidebar role={role} user={user} onClose={closeDrawer} />
        </div>
      </dialog>
      <div className="portal-column">
        <Topbar
          role={role}
          user={user}
          onMenu={openDrawer}
          onHelp={() => help.current?.showModal()}
        />
        <main id="portal-main" className="portal-main" tabIndex={-1}>
          <WorkspaceContext.Provider value={views}>{children}</WorkspaceContext.Provider>
        </main>
        <SiteFooter
          onPrivacy={() => privacy.current?.showModal()}
          onHelp={() => help.current?.showModal()}
        />
      </div>
      <dialog
        ref={privacy}
        className="portal-help workspace-guide privacy-guide"
        aria-labelledby="privacy-heading"
        data-backdrop-close
      >
        <header>
          <span>{branding.privacy}</span>
          <button
            type="button"
            className="portal-icon"
            aria-label={branding.close}
            onClick={() => privacy.current?.close()}
          >
            <branding.closeIcon aria-hidden="true" size={19} />
          </button>
        </header>
        <h2 id="privacy-heading">{branding.privacyHeading}</h2>
        <p>{branding.privacyNotice}</p>
        <footer>{connected ? branding.privacyLive : branding.privacyPreview}</footer>
      </dialog>
      <WorkspaceHelp role={role} dialog={help} />
    </div>
  );
}
