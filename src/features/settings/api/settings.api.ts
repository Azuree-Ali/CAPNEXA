import { adminName, apiRequest, connected } from "@/lib/api/api-client";
import { adminProfileContent as c } from "../content/adminProfile.content";
import { profile, receipt } from "../schemas/settings.schema";
import type {
  AdminProfileDto,
  UpdateAdminProfileDto,
  ChangeAdminEmailDto,
  EmailChangeResponse,
  ChangeAdminPasswordDto,
} from "../types/settings.types";
const path = "/api/Admin/Profile";
// [BACKEND-API] Account GET /api/Admin/Profile · no payload -> AdminProfileDto replaces seed.
export async function readProfile(signal: AbortSignal): Promise<AdminProfileDto> {
  await Promise.resolve();
  signal.throwIfAborted();
  const name = adminName() ?? c.names;
  if (!connected) return { ...c.seed, fullName: name.firstName + " " + name.lastName };
  // [BACKEND-API] GET /api/Admin/Profile · no payload -> AdminProfileDto replaces seed.
  return apiRequest(path, "GET", profile, undefined, signal);
}
// [BACKEND-API] Save name PUT /api/Admin/Profile · UpdateAdminProfileDto -> AdminProfileDto replaces seed.
export async function saveName(
  body: UpdateAdminProfileDto,
  signal: AbortSignal,
): Promise<AdminProfileDto> {
  if (!connected) return { ...c.seed, fullName: body.firstName + " " + body.lastName };
  // [BACKEND-API] PUT /api/Admin/Profile · UpdateAdminProfileDto -> AdminProfileDto replaces seed.
  return apiRequest(path, "PUT", profile, body, signal);
}
// [BACKEND-API] Request confirmation POST /api/Admin/Profile/email-change · ChangeAdminEmailDto -> EmailChangeResponse replaces receipt.
export async function requestEmail(
  body: ChangeAdminEmailDto,
  signal: AbortSignal,
): Promise<EmailChangeResponse> {
  if (!connected) return c.receipt;
  // [BACKEND-API] POST /api/Admin/Profile/email-change · ChangeAdminEmailDto -> EmailChangeResponse replaces receipt.
  return apiRequest(path + "/email-change", "POST", receipt, body, signal);
}
// [BACKEND-API] Rotate password POST /api/Admin/Profile/password · ChangeAdminPasswordDto -> 204 void.
export async function changePassword(
  body: ChangeAdminPasswordDto,
  signal: AbortSignal,
): Promise<void> {
  if (!connected) return;
  // [BACKEND-API] POST /api/Admin/Profile/password · ChangeAdminPasswordDto -> 204 void.
  return apiRequest(
    path + "/password",
    "POST",
    (v): v is undefined => v === undefined,
    body,
    signal,
    204,
  );
}
