import { useEffect, useState } from "react";
import { ApiHttpError } from "@/lib/api/api-client";

type AuditRequestState<T> =
  | { status: "loading" }
  | { status: "success"; data: T }
  | { status: "error" | "missing" | "forbidden" };

export function useAuditRequest<Q, T>(
  load: (request: Q, signal: AbortSignal) => Promise<T>,
  request: Q,
) {
  const [revision, setRevision] = useState(0);
  const [result, setResult] = useState<{
    request: Q;
    revision: number;
    state: AuditRequestState<T>;
  }>();

  useEffect(() => {
    const controller = new AbortController();
    const settle = (state: AuditRequestState<T>) => {
      if (!controller.signal.aborted) setResult({ request, revision, state });
    };
    void load(request, controller.signal).then(
      (data) => settle({ status: "success", data }),
      (error: unknown) => {
        if (error instanceof ApiHttpError && error.status === 404) settle({ status: "missing" });
        else if (error instanceof ApiHttpError && error.status === 403)
          settle({ status: "forbidden" });
        else settle({ status: "error" });
      },
    );
    return () => controller.abort();
  }, [load, request, revision]);

  const state: AuditRequestState<T> =
    result?.revision === revision && result.request === request
      ? result.state
      : { status: "loading" };

  return { state, refresh: () => setRevision((value) => value + 1) };
}
