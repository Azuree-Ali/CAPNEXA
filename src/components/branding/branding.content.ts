import { X, type LucideIcon } from "lucide-react";
export interface BrandingContent {
  closeIcon: LucideIcon;
  privacyHeading: string;
  privacyPreview: string;
  privacyLive: string;
  name: string;
  accentIndex: number;
  symbol: string;
  tagline: string;
  copyright: string;
  rights: string;
  privacy: string;
  help: string;
  footerNavigation: string;
  privacyNotice: string;
  close: string;
}
export const branding: BrandingContent = {
  closeIcon: X,
  privacyHeading: "Protect university records",
  privacyPreview: "Preview uses fictional records. Keep personal information out of sample forms.",
  privacyLive: "For data access or correction requests, contact your university administrator.",
  name: "CAPNEXA",
  accentIndex: 5,
  symbol: "/branding/logo.png",
  tagline: "The Connected Capstone Journey",
  copyright: "©",
  rights: "All rights reserved.",
  privacy: "Privacy",
  help: "Help",
  footerNavigation: "Footer support",
  privacyNotice:
    "Only open records required for your university duties. Keep student files and audit details within approved university systems. Sign out before leaving a shared device.",
  close: "Close",
};
