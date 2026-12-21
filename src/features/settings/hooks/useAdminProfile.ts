import { useEffect, useRef, useState, type FormEvent } from "react";

import { ApiHttpError, connected, setSession, updateAccountName } from "@/lib/api/api-client";
import { adminProfileContent as c } from "../content/adminProfile.content";
import { readProfile, saveName, changePassword, requestEmail } from "../api/settings.api";
import type { AdminProfileDto } from "../types/settings.types";
type Action = "name" | "email" | "password";
function message(error: unknown) {
  if (!(error instanceof ApiHttpError)) return c.error;
  if (error.status === 403) return c.denied;
  if (error.status === 404) return c.empty;
  return error.message;
}
export function useAdminProfile() {
  const [revision, setRevision] = useState(0);
  const [data, setData] = useState<AdminProfileDto>();
  const [error, setError] = useState("");
  const [busy, setBusy] = useState<Action>();
  const [notice, setNotice] = useState<{ action: Action; message: string; failure: boolean }>();
  const write = useRef<AbortController | null>(null);

  useEffect(() => {
    const abort = new AbortController();
    // [BACKEND-API] GET /api/Admin/Profile · no payload -> AdminProfileDto replaces seed.
    readProfile(abort.signal).then(
      (value) => {
        if (!abort.signal.aborted) setData(value);
      },
      (e: unknown) => {
        if (!abort.signal.aborted) setError(message(e));
      },
    );
    return () => {
      abort.abort();
      write.current?.abort();
    };
  }, [revision]);
  function retry() {
    setError("");
    setRevision((n) => n + 1);
  }
  function submit(action: Action) {
    return async (event: FormEvent<HTMLFormElement>) => {
      event.preventDefault();
      if (write.current || !data) return;
      const form = event.currentTarget;
      const entries = new FormData(form);
      const value = (key: string) => String(entries.get(key) ?? "");
      const currentPassword = value("currentPassword");
      const controller = new AbortController();
      const { signal } = controller;
      write.current = controller;
      setBusy(action);
      setNotice(undefined);
      const report = (message: string, failure = true) => setNotice({ action, message, failure });
      try {
        if (action === "name") {
          const firstName = value("firstName").trim(),
            lastName = value("lastName").trim();
          if ([firstName, lastName].some((n) => n.length < 2 || n.length > 100))
            return report(c.invalid);
          // [BACKEND-API] PUT /api/Admin/Profile · UpdateAdminProfileDto -> AdminProfileDto replaces seed.
          const result = await saveName({ firstName, lastName }, signal);
          signal.throwIfAborted();
          setData(result);
          updateAccountName({ firstName, lastName });
          report(c.saved, false);
        } else if (action === "email") {
          // [BACKEND-API] POST /api/Admin/Profile/email-change · ChangeAdminEmailDto -> EmailChangeResponse replaces receipt.
          const result = await requestEmail(
            { newEmail: value("newEmail").trim(), currentPassword },
            signal,
          );
          signal.throwIfAborted();
          form.reset();
          report(
            !connected
              ? c.previewSent
              : result.code === "email_unchanged"
                ? result.message
                : c.sent,
            false,
          );
        } else {
          const newPassword = value("newPassword"),
            confirmPassword = value("confirmPassword");
          if (newPassword !== confirmPassword) return report(c.mismatch);
          if (newPassword === currentPassword) return report(c.different);
          if (
            newPassword.length < 8 ||
            newPassword.length > 100 ||
            !/[A-Z]/.test(newPassword) ||
            !/[a-z]/.test(newPassword) ||
            !/[0-9]/.test(newPassword) ||
            !/[^a-zA-Z0-9]/.test(newPassword)
          )
            return report(c.passwordHint);
          // [BACKEND-API] POST /api/Admin/Profile/password · ChangeAdminPasswordDto -> 204 void.
          await changePassword({ currentPassword, newPassword, confirmPassword }, signal);
          signal.throwIfAborted();
          form.reset();
          if (!connected) return report(c.previewPassword, false);
          setSession(null, false, "password-changed");
        }
      } catch (e: unknown) {
        if (!signal.aborted) report(message(e));
      } finally {
        write.current = null;
        if (!signal.aborted) setBusy(undefined);
      }
    };
  }
  return { data, error, retry, busy, notice, submit, clear: () => setNotice(undefined) };
}
