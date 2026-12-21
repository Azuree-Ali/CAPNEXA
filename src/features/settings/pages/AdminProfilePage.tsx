import { WorkspaceHeading } from "@/components/layout/WorkspaceHeading";
import { adminName, connected, setSession } from "@/lib/api/api-client";
import { adminProfileContent as c } from "../content/adminProfile.content";
import { useAdminProfile } from "../hooks/useAdminProfile";
export function AdminProfilePage() {
  const { data, error, retry, busy, notice, submit, clear } = useAdminProfile();
  const user = adminName() ?? c.names;
  const match = data?.fullName === user.firstName + " " + user.lastName;
  function feedback(action: "name" | "email" | "password", label: string) {
    return (
      <>
        <button disabled={!!busy}>{busy === action ? c.saving : label}</button>
        {notice?.action === action && (
          <p role={notice.failure ? "alert" : "status"}>{notice.message}</p>
        )}
      </>
    );
  }
  return (
    <section className="academic-workspace admin-record">
      <WorkspaceHeading title={c.title} description={c.description} preview={!connected} />
      {error ? (
        <div role="alert">
          {error} <button onClick={retry}>{c.retry}</button>
        </div>
      ) : !data ? (
        <p role="status">{c.loading}</p>
      ) : (
        <div className="record-grid">
          <section className="record-panel">
            <h2>{c.personal}</h2>
            <strong>{data.fullName}</strong>
            <p>
              {c.created} ·{" "}
              {new Date(data.createdAt).toLocaleDateString("en-GB", {
                dateStyle: "long",
                timeZone: "UTC",
              })}
            </p>
            <form onSubmit={submit("name")} onInput={clear}>
              <div className="record-names">
                <label>
                  {c.first}
                  <input
                    name="firstName"
                    autoComplete="given-name"
                    required
                    minLength={2}
                    maxLength={100}
                    defaultValue={match ? user.firstName : ""}
                  />
                </label>
                <label>
                  {c.last}
                  <input
                    name="lastName"
                    autoComplete="family-name"
                    required
                    minLength={2}
                    maxLength={100}
                    defaultValue={match ? user.lastName : ""}
                  />
                </label>
              </div>
              {feedback("name", c.save)}
            </form>
            <form onSubmit={submit("email")} onInput={clear}>
              <label>
                {c.email}
                <input
                  name="newEmail"
                  type="email"
                  autoComplete="email"
                  required
                  maxLength={256}
                  defaultValue={data.email ?? ""}
                />
              </label>
              <label>
                {c.current}
                <input
                  name="currentPassword"
                  type="password"
                  required
                  autoComplete="current-password"
                />
              </label>
              {feedback("email", c.send)}
              {connected && notice?.action === "email" && !notice.failure && (
                <button type="button" className="secondary" onClick={() => setSession(null)}>
                  {c.signIn}
                </button>
              )}
            </form>
          </section>
          <section className="record-panel">
            <h2>{c.security}</h2>
            <form onSubmit={submit("password")} onInput={clear}>
              <label>
                {c.current}
                <input
                  type="password"
                  name="currentPassword"
                  autoComplete="current-password"
                  required
                />
              </label>
              <label>
                {c.next}
                <input
                  type="password"
                  name="newPassword"
                  autoComplete="new-password"
                  aria-describedby="policy"
                  required
                  minLength={8}
                  maxLength={100}
                />
              </label>
              <p id="policy">{c.passwordHint}</p>
              <label>
                {c.confirm}
                <input
                  type="password"
                  name="confirmPassword"
                  autoComplete="new-password"
                  required
                />
              </label>
              {feedback("password", c.security)}
            </form>
          </section>
        </div>
      )}
    </section>
  );
}
