import { useLocation, useNavigate } from "react-router-dom";
export function useRecordReturn() {
  const location = useLocation();
  const navigate = useNavigate();
  const state: unknown = location.state;
  const origin =
    state &&
    typeof state === "object" &&
    "sourceKey" in state &&
    "origin" in state &&
    typeof state.origin === "string" &&
    /^\/admin\/(projects(?:\/\d+)?|dashboard|submissions)(\?|$)/.test(state.origin)
      ? state.origin
      : null;
  return { origin, back: () => navigate(-1) };
}
