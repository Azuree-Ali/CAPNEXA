export interface LoginValues {
  email: string;
  password: string;
}
export interface RecoveryValues {
  email: string;
}
export type FieldErrors = Partial<Record<"email" | "password", string>>;
export interface PreviewResult {
  mode: "preview" | "authenticated";
  message: string;
}
