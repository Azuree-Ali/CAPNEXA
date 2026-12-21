import { useNavigate } from "react-router-dom";
import { signIn } from "../api/identity.api";
import { useAuthRequest } from "./useAuthRequest";
import { ApiHttpError, connected, setSession } from "@/lib/api/api-client";
import { loginCopy as copy } from "../content/login.content";
import type { LoginValues, PreviewResult } from "../types/auth.types";
export function useLogin() {
  const navigate = useNavigate();
  return useAuthRequest(async (values: LoginValues, signal): Promise<PreviewResult> => {
    if (!connected) {
      // This marker only demonstrates form submission. Preview never establishes a session.
      const account = copy.previewAccounts.find(
        (item) => item.email && item.email.toLowerCase() === values.email.toLowerCase(),
      );
      if (!account || values.password !== copy.previewMarker) throw new Error(copy.previewMismatch);
      navigate(account.destination, { replace: true });
      return { mode: "preview", message: copy.success };
    }
    // [BACKEND-API] Authenticate university staff. POST /api/Identity/Auth/login. LoginDto -> AuthResponseDto.
    const session = await signIn({ email: values.email, password: values.password }, signal).catch(
      (cause: unknown) => {
        signal.throwIfAborted();
        throw new Error(
          cause instanceof ApiHttpError && [400, 401, 403].includes(cause.status)
            ? copy.invalid
            : copy.unavailable,
        );
      },
    );
    signal.throwIfAborted();
    const roles = session.user.roles;
    if (!roles.includes("Admin") && !roles.includes("Supervisor")) throw new Error(copy.denied);
    setSession(session);
    navigate(roles.includes("Admin") ? "/admin/students" : "/supervisor/profile", {
      replace: true,
    });
    return { mode: "authenticated", message: copy.success };
  });
}
