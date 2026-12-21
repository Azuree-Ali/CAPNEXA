import { type RefObject } from "react";
import { Link, useLocation } from "react-router-dom";
import type { PortalRole } from "@/config/navigation";
import { connected } from "@/lib/api/api-client";
import { portalCopy } from "./portal.content";
import { workspaceHelp as copy } from "./workspaceHelp.content";

interface WorkspaceHelpProps {
  role: PortalRole;
  dialog: RefObject<HTMLDialogElement | null>;
}
export function WorkspaceHelp({ role, dialog }: WorkspaceHelpProps) {
  const { pathname } = useLocation();
  const section = pathname.split("/")[2]?.toLowerCase();
  const guide =
    role === "Supervisor"
      ? connected
        ? copy.supervisorLive
        : copy.supervisor
      : (copy.guides[section] ?? copy.fallback);
  const close = () => dialog.current?.close();
  return (
    <dialog
      ref={dialog}
      className="portal-help workspace-guide"
      aria-labelledby="portal-help-title"
      data-backdrop-close
    >
      <header>
        <span>
          <copy.icons.guide size={18} aria-hidden="true" />
          {copy.label}
        </span>
        <button
          type="button"
          className="portal-icon"
          autoFocus
          onClick={close}
          aria-label={portalCopy.closeHelp}
        >
          <copy.icons.close size={19} aria-hidden="true" />
        </button>
      </header>
      <h2 id="portal-help-title">{guide.title}</h2>
      <ol>
        {guide.steps.map((step, index) => (
          <li key={step}>
            <span aria-hidden="true">{index + 1}</span>
            {step}
          </li>
        ))}
      </ol>
      {guide.action && (
        <Link to={guide.action.to} onClick={close}>
          {guide.action.label}
          <copy.icons.next size={16} aria-hidden="true" />
        </Link>
      )}
      {(!connected || role === "Admin") && (
        <footer>
          {role === "Admin" && <p>{copy.search}</p>}
          {!connected && <p>{copy.preview}</p>}
        </footer>
      )}
    </dialog>
  );
}
