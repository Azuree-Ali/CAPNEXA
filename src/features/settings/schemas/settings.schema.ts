import { isObject } from "@/lib/api/api-client";
import type { AdminProfileDto, EmailChangeResponse } from "../types/settings.types";
export function profile(v: unknown): v is AdminProfileDto {
  return (
    isObject(v) &&
    typeof v.fullName === "string" &&
    (typeof v.email === "string" || v.email === null) &&
    typeof v.createdAt === "string" &&
    Number.isFinite(Date.parse(v.createdAt))
  );
}
export function receipt(v: unknown): v is EmailChangeResponse {
  return (
    isObject(v) &&
    (v.code === "email_change_confirmation_sent" || v.code === "email_unchanged") &&
    typeof v.message === "string"
  );
}
