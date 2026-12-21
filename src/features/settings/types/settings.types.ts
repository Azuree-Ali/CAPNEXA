export interface AdminProfileDto {
  fullName: string;
  email: string | null;
  createdAt: string;
}
export interface UpdateAdminProfileDto {
  firstName: string;
  lastName: string;
}
export interface ChangeAdminEmailDto {
  newEmail: string;
  currentPassword: string;
}
export interface EmailChangeResponse {
  code: "email_change_confirmation_sent" | "email_unchanged";
  message: string;
}
export interface ChangeAdminPasswordDto {
  currentPassword: string;
  newPassword: string;
  confirmPassword: string;
}
