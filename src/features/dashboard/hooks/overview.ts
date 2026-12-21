import { useEffect, useSyncExternalStore } from "react";
import { connected, subscribeSession, currentUser } from "@/lib/api/api-client";
import { subscribe } from "@/features/students/hooks/studentPreview";
import { watchChanges, type OverviewKey } from "./overviewChanges";
import { liveResult, previewResult, type OverviewResult } from "./dashboard-queues";

type Result = OverviewResult | "failed" | undefined;
type Overview = Partial<Record<OverviewKey, Result>>;
const keys: OverviewKey[] = ["students", "supervisors", "projects", "proposals", "assignments"];
const requests = new Map<OverviewKey, AbortController>();
const listeners = new Set<() => void>();
let state: Overview = {};
function publish(next: Overview) {
  state = next;
  listeners.forEach((notify) => notify());
}
function update(key: OverviewKey, value: Result) {
  publish({ ...state, [key]: value });
}
export function refreshOverview(keysToRead = keys) {
  if (!connected) {
    const next = { ...state };
    for (const key of keysToRead) next[key] = previewResult(key);
    publish(next);
    return;
  }
  for (const key of keysToRead) {
    requests.get(key)?.abort();
    const request = new AbortController();
    requests.set(key, request);
    update(key, undefined);
    function finish(value: Result) {
      if (request.signal.aborted) return;
      requests.delete(key);
      update(key, value);
    }
    // [BACKEND-API] GET /api/Admin/{Students,Supervisors,AssignedProjects,ProjectProposals,ProjectAssignments/unassigned}.
    // Admin{Student,Supervisor,AssignedProject,Proposal,UnassignedProjects}QueryDto -> corresponding list DTOs in dashboard-queues.
    void liveResult(key, request.signal).then(
      (result) => finish(result),
      () => finish("failed"),
    );
  }
}
export function publishDirectoryCount(key: OverviewKey, totalCount: number) {
  if (!connected) return;
  requests.get(key)?.abort();
  requests.delete(key);
  update(key, { totalCount });
}
function reset() {
  requests.forEach((request) => request.abort());
  requests.clear();
  publish({});
}
function listen(notify: () => void) {
  listeners.add(notify);
  return () => {
    listeners.delete(notify);
  };
}
const snapshot = () => state;
export function useOverview() {
  return useSyncExternalStore(listen, snapshot);
}
export function useAdminRecords() {
  useEffect(() => {
    if (!connected) refreshOverview();
    const stop = watchChanges((changed) =>
      refreshOverview(changed.filter((key) => !connected || key in state)),
    );
    const identity = currentUser()?.id;
    const unsubscribe = connected
      ? subscribeSession(() => {
          if (currentUser()?.id !== identity) reset();
        })
      : subscribe(() => refreshOverview(["students"]));
    return () => {
      stop();
      unsubscribe();
      reset();
    };
  }, []);
}
