import { AtSign, type LucideIcon } from "lucide-react";
export interface AuthFieldsContent {
  universityEmail: string;
  emailPlaceholder: string;
  emailIcon: LucideIcon;
  missingEmail: string;
  missingAt: string;
  invalidEmail: string;
  missingPassword: string;
  unexpectedError: string;
}
export const authFieldsCopy: AuthFieldsContent = {
  universityEmail: "University email",
  emailPlaceholder: "name@university.edu",
  emailIcon: AtSign,
  missingEmail: "Please enter your university email.",
  missingAt: "Please include an '@' in the email address.",
  invalidEmail: "Please enter a valid email address.",
  missingPassword: "Please enter your password.",
  unexpectedError: "An unexpected error occurred.",
};
