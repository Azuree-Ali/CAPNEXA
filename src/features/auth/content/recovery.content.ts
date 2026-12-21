import {
  ArrowRight,
  Info,
  LoaderCircle,
  ArrowLeft,
  RotateCcwKey,
  type LucideIcon,
} from "lucide-react";
export interface RecoveryContent {
  icons: Record<"back" | "info" | "submit" | "pending" | "reset", LucideIcon>;
  title: string;
  previewResult: string;
  liveTitle: string;
  separator: string;
  facultyPortal: string;
  resetYourPassword: string;
  enterTheEmailAddressAssociatedWithYourAccount: string;
  backToSignIn: string;
  previewNotice: string;
  liveUnavailable: string;
  sendingRequest: string;
  sendResetInstructions: string;
}
export const recoveryCopy: RecoveryContent = {
  icons: {
    back: ArrowLeft,
    info: Info,
    submit: ArrowRight,
    pending: LoaderCircle,
    reset: RotateCcwKey,
  },
  title: "Password recovery",
  previewResult: "Preview only. No recovery email was sent.",
  liveTitle: "Account support",
  separator: "|",
  facultyPortal: "Staff portal",
  resetYourPassword: "Reset your password",
  enterTheEmailAddressAssociatedWithYourAccount:
    "Use the university email for your administrator or supervisor account.",
  backToSignIn: "Back to sign-in",
  previewNotice: "This is a demonstration. No recovery email will be sent.",
  liveUnavailable:
    "Online password recovery is unavailable. Contact your university administrator.",
  sendingRequest: "Sending request...",
  sendResetInstructions: "Simulate Recovery Request",
};
