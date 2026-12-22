import { loginCopy as copy } from "@/features/auth/content/login.content";
import { connected, needsPasswordSignIn } from "@/lib/api/api-client";
import { AuthBrandPanel } from "../components/AuthBrandPanel";
import { LoginForm } from "../components/LoginForm";
export function LoginPage() {
  return (
    <div className="login-container">
      <section className="login-card">
        <AuthBrandPanel />
        <div className="login-form-panel">
          <div className="login-form-content">
            <span className="staff-identity">
              <copy.icons.access aria-hidden="true" size={22} strokeWidth={1.65} />
              {copy.portalLabel}
            </span>
            <h2>{copy.welcomeBack}</h2>
            {connected && <p className="form-intro">{copy.signInHint}</p>}
            {needsPasswordSignIn() && <p role="status">{copy.passwordChanged}</p>}
            <LoginForm />
          </div>
        </div>
      </section>
    </div>
  );
}
