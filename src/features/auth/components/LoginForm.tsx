import { loginCopy as copy } from "@/features/auth/content/login.content";
import { connected } from "@/lib/api/api-client";
import { useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import { EmailField } from "./EmailField";
import { PasswordField } from "./PasswordField";
import { FormFeedback } from "./FormFeedback";
import { useLogin } from "../hooks/useLogin";
import { validateLogin } from "../schemas/login.schema";
import type { FieldErrors, LoginValues } from "../types/auth.types";
export function LoginForm() {
  const [values, setValues] = useState<LoginValues>({ email: "", password: "" });
  const [errors, setErrors] = useState<FieldErrors>({});
  const { submit, pending, error, result, clearFeedback } = useLogin();
  function update<K extends keyof LoginValues>(key: K, value: LoginValues[K]) {
    setValues((old) => ({ ...old, [key]: value }));
    if (key === "email" || key === "password") setErrors((old) => ({ ...old, [key]: undefined }));
    clearFeedback();
  }
  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const next = validateLogin(values);
    setErrors(next);
    const field = next.email ? "email" : next.password ? "password" : undefined;
    if (field) {
      event.currentTarget.querySelector<HTMLInputElement>(`[name="${field}"]`)?.focus();
      return;
    }
    await submit({ ...values, email: values.email.trim() });
    setValues((old) => ({ ...old, password: "" }));
  }
  return (
    <form onSubmit={handleSubmit} noValidate aria-busy={pending} className="auth-form">
      {!connected && (
        <fieldset className="staff-accounts" disabled={pending}>
          <legend>{copy.previewTitle}</legend>
          <p>{copy.previewHint}</p>
          <div>
            {copy.previewAccounts.map(({ role, label, email, icon: Icon }) => (
              <button
                type="button"
                key={role}
                aria-pressed={values.email === email && values.password === copy.previewMarker}
                onClick={() => {
                  setValues({ email, password: copy.previewMarker });
                  setErrors({});
                  clearFeedback();
                }}
              >
                <Icon size={19} aria-hidden="true" />
                <span>
                  {label}
                  <small dir="ltr">{email}</small>
                </span>
              </button>
            ))}
          </div>
        </fieldset>
      )}
      <EmailField
        value={values.email}
        onChange={(v) => update("email", v)}
        error={errors.email}
        disabled={pending}
      />
      <PasswordField
        value={values.password}
        onChange={(v) => update("password", v)}
        error={errors.password}
        disabled={pending}
      />
      <div className="form-options">
        <Link to="/forgot-password">{copy.forgotPassword}</Link>
      </div>
      <FormFeedback error={error} message={result?.message} />
      <button type="submit" className="primary-button" disabled={pending}>
        {pending ? (
          <>
            <copy.icons.pending aria-hidden="true" size={18} className="spin" />
            {copy.signingIn}
          </>
        ) : (
          <>
            {copy.signIn}
            <copy.icons.submit aria-hidden="true" size={18} />
          </>
        )}
      </button>
    </form>
  );
}
