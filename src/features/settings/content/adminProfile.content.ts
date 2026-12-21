import type {
  AdminProfileDto,
  UpdateAdminProfileDto,
  EmailChangeResponse,
} from "../types/settings.types";
export interface AdminProfileContent {
  title: string;
  description: string;
  personal: string;
  security: string;
  created: string;
  first: string;
  last: string;
  email: string;
  current: string;
  next: string;
  confirm: string;
  save: string;
  send: string;
  loading: string;
  retry: string;
  error: string;
  invalid: string;
  saved: string;
  passwordHint: string;
  different: string;
  mismatch: string;
  sent: string;
  previewSent: string;
  previewPassword: string;
  saving: string;
  empty: string;
  denied: string;
  signIn: string;
  seed: AdminProfileDto;
  names: UpdateAdminProfileDto;
  receipt: EmailChangeResponse;
}
export const adminProfileContent: AdminProfileContent = {
  title: "Admin profile",
  description: "Manage your name, email address and password.",
  personal: "Personal information",
  security: "Change password",
  created: "Account created",
  first: "First name",
  last: "Last name",
  email: "Email address",
  current: "Current password",
  next: "New password",
  confirm: "Confirm new password",
  save: "Save name",
  send: "Send confirmation link",
  loading: "Loading your profile…",
  retry: "Retry",
  error: "The request failed. Please try again.",
  invalid: "Enter 2–100 characters for each name.",
  saved: "Name saved.",
  passwordHint: "Use 8–100 characters with uppercase and lowercase letters, a digit and a symbol.",
  different: "Choose a different password.",
  mismatch: "The passwords do not match.",
  sent: "Check your new inbox. Confirm the change there, then sign in again.",
  previewSent: "Preview only. No confirmation email was sent.",
  previewPassword: "Preview only. No password was changed.",
  saving: "Saving…",
  empty: "No profile is available for this account.",
  denied: "You do not have access to this account.",
  signIn: "Sign in again",
  seed: {
    fullName: "Dr. Omar Hassan",
    email: "omar.hassan@example.edu",
    createdAt: "2025-09-01T00:00:00Z",
  },
  names: { firstName: "Dr. Omar", lastName: "Hassan" },
  receipt: { code: "email_change_confirmation_sent", message: "Preview only." },
};
