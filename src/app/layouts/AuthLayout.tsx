import { connected } from "@/lib/api/api-client";
import { loginCopy } from "@/features/auth/content/login.content";
import { recoveryCopy } from "@/features/auth/content/recovery.content";
import "@/styles/staff-access.css";
import { accessStates } from "@/features/auth/content/accessState.content";
import { SiteFooter } from "../../components/layout/SiteFooter";
import { branding } from "../../components/branding/branding.content";
import { useEffect, useRef, useState } from "react";
import { Outlet, useLocation } from "react-router-dom";
import { X } from "lucide-react";
import { BrandLogo } from "../../components/branding/BrandLogo";

export function AuthLayout() {
  const [info, setInfo] = useState<string | null>(null);
  const dialogRef = useRef<HTMLDialogElement>(null);
  const { pathname } = useLocation();

  useEffect(() => {
    const pageTitle =
      pathname === "/forgot-password"
        ? recoveryCopy.title
        : pathname === "/login"
          ? loginCopy.title
          : pathname === "/session-expired"
            ? accessStates.expired.title
            : pathname === "/forbidden"
              ? accessStates.forbidden.title
              : accessStates.missing.title;

    document.title = `${pageTitle} | ${branding.name}`;
  }, [pathname]);

  useEffect(() => {
    if (info && !dialogRef.current?.open) {
      dialogRef.current?.showModal();
    }
  }, [info]);

  function closeDialog() {
    dialogRef.current?.close();
  }

  function infoButton(label: string) {
    return (
      <button type="button" className="text-button" onClick={() => setInfo(label)}>
        {label}
      </button>
    );
  }

  return (
    <div className="auth-layout">
      <a className="skip-link" href="#main-content">
        {loginCopy.skip}
      </a>

      <header className="site-header">
        <div className="header-inner">
          <div className="header-brand">
            <BrandLogo variant="header" />
          </div>

          <nav aria-label={loginCopy.support}>
            {infoButton(branding.privacy)}
            {infoButton(branding.help)}
          </nav>
        </div>
      </header>

      <main id="main-content" className="auth-main">
        <Outlet />
      </main>

      <SiteFooter
        onPrivacy={() => setInfo(branding.privacy)}
        onHelp={() => setInfo(branding.help)}
      />
      <dialog
        ref={dialogRef}
        className="info-dialog"
        aria-labelledby="info-title"
        data-backdrop-close
        onClose={() => setInfo(null)}
      >
        <button
          type="button"
          className="dialog-close"
          aria-label={branding.close}
          onClick={closeDialog}
        >
          <X size={20} aria-hidden="true" />
        </button>

        <h2 id="info-title">{info}</h2>

        <p>
          {info === branding.privacy
            ? loginCopy.privacy
            : connected
              ? loginCopy.help
              : loginCopy.previewHelp}
        </p>

        <button type="button" className="primary-button" onClick={closeDialog}>
          {branding.close}
        </button>
      </dialog>
    </div>
  );
}
