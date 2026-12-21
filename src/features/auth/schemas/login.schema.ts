import type { FieldErrors, LoginValues } from "../types/auth.types";
import { authFieldsCopy as copy } from "../content/authFields.content";
export function validateEmail(email: string): string | undefined {
  if (!email.trim()) return copy.missingEmail;
  if (!email.includes("@")) return copy.missingAt;
  // The identity service determines eligibility. No university domain is assumed.
  if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim())) return copy.invalidEmail;
}
export function validateLogin(values: LoginValues): FieldErrors {
  return {
    email: validateEmail(values.email),
    password: values.password.length === 0 ? copy.missingPassword : undefined,
  };
}
