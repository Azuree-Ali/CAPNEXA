import {
  GraduationCap,
  ArrowRight,
  LockKeyhole,
  Eye,
  EyeOff,
  ShieldUser,
  LoaderCircle,
  Landmark,
  ClipboardCheck,
  ShieldCheck,
  UsersRound,
  type LucideIcon,
} from "lucide-react";
import { adminProfileContent } from "@/features/settings/content/adminProfile.content";
import { profileCopy } from "@/features/settings/content/profile.content";
import type { PortalRole } from "@/config/navigation";

export interface PreviewAccount {
  role: PortalRole;
  label: string;
  email: string;
  icon: LucideIcon;
  destination: string;
}
export interface LoginContent {
  icons: Record<"access" | "lock" | "show" | "hide" | "submit" | "pending", LucideIcon>;
  portalLabel: string;
  passwordChanged: string;
  welcomeBack: string;
  signInHint: string;
  forgotPassword: string;
  signingIn: string;
  signIn: string;
  aboutCAPNEXA: string;
  brandHeading: string;
  brandIntro: string;
  features: readonly { icon: LucideIcon; title: string; text: string }[];
  showPassword: string;
  hidePassword: string;
  password: string;
  passwordPlaceholder: string;
  campus: string;
  previewTitle: string;
  previewHint: string;
  previewAccounts: readonly PreviewAccount[];
  previewMarker: string;
  previewMismatch: string;
  denied: string;
  invalid: string;
  unavailable: string;
  success: string;
  help: string;
  previewHelp: string;
  privacy: string;
  skip: string;
  support: string;
  title: string;
}
export const loginCopy: LoginContent = {
  icons: {
    access: ShieldUser,
    lock: LockKeyhole,
    show: Eye,
    hide: EyeOff,
    submit: ArrowRight,
    pending: LoaderCircle,
  },
  title: "Sign in",
  skip: "Skip to content",
  support: "Support links",
  portalLabel: "University staff portal",
  passwordChanged: "Password changed. Sign in again.",
  welcomeBack: "Welcome back",
  signInHint: "Sign in with your university email. Your account determines which workspace opens.",
  forgotPassword: "Forgot password?",
  signingIn: "Signing in…",
  signIn: "Sign In",
  aboutCAPNEXA: "About CAPNEXA",
  brandHeading: "Your Capstone Journey, Connected",
  brandIntro: "One university portal for administrators and supervisors.",
  features: [
    {
      icon: ClipboardCheck,
      title: "Project administration",
      text: "Review proposals and assign supervisors to teams.",
    },
    {
      icon: UsersRound,
      title: "Faculty supervision",
      text: "Manage your faculty profile and research interests.",
    },
    {
      icon: ShieldCheck,
      title: "Individual access",
      text: "Use your own university account for your assigned role.",
    },
  ],
  showPassword: "Show password",
  hidePassword: "Hide password",
  password: "Password",
  passwordPlaceholder: "Enter your password",
  campus: "/branding/campus.svg",
  previewTitle: "Preview accounts",
  previewHint: "Choose a sample account, then select Sign In. Do not enter real credentials.",
  previewAccounts: [
    {
      role: "Admin",
      label: "Administrator",
      email: adminProfileContent.seed.email ?? "",
      icon: Landmark,
      destination: "/admin/dashboard",
    },
    {
      role: "Supervisor",
      label: "Supervisor",
      email: profileCopy.fixtures.Supervisor.email,
      icon: GraduationCap,
      destination: "/supervisor/profile",
    },
  ],
  previewMarker: "Preview only",
  previewMismatch: "Choose a preview account to fill both fields, then select Sign In.",
  denied: "This portal requires an administrator or supervisor account.",
  invalid: "Sign-in failed. Check your university email and password and try again.",
  unavailable: "Sign-in is unavailable. Please try again later.",
  success: "Signed in.",
  help: "Use the university email registered to your staff account. If you cannot sign in or your role is incorrect, contact your university IT team.",
  previewHelp:
    "Select Administrator or Supervisor to fill the sample fields, then select Sign In. To switch accounts, sign out first.",
  privacy:
    "Use your own account and sign out on shared devices. Never share a password or send it to support.",
};
