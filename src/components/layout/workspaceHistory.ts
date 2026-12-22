import { createContext, useContext, useLayoutEffect, useState } from "react";
import { useLocation } from "react-router-dom";
import type { AuditCategory, AuditRequest } from "@/features/audit-logs/types/audit-logs.types";
import type { ProposalStatus } from "@/features/dashboard/types/operations.types";
interface DirectoryState {
  department: string;
  year: string;
  page: number;
  proposalStatus: ProposalStatus;
  isActiveFilter: "" | "true" | "false";
  hasCapacityFilter: "" | "true" | "false";
  search: string;
  query: string;
}
interface Views {
  directory: DirectoryState;
  audit: { category: AuditCategory; requests: Record<AuditCategory, AuditRequest> };
}
export interface WorkspaceHistory {
  directory: Map<string, Views["directory"]>;
  audit: Map<string, Views["audit"]>;
}
export const WorkspaceContext = createContext<WorkspaceHistory | null>(null);

// Keep filters in this signed-in shell only. Rows and credentials are never cached.
export function usePreviousView<K extends keyof Views>(kind: K) {
  const history = useContext(WorkspaceContext);
  const { key } = useLocation();
  const [view] = useState(() => history?.[kind].get(key) as Views[K] | undefined);
  return view;
}
export function useRememberView<K extends keyof Views>(kind: K, view: Views[K]) {
  const history = useContext(WorkspaceContext);
  const { key } = useLocation();
  useLayoutEffect(() => {
    if (!history) return;
    const entries: Map<string, Views[K]> = history[kind] as Map<string, Views[K]>;
    entries.set(key, view);
    if (entries.size > 40) entries.delete(entries.keys().next().value ?? "");
  }, [key, history, kind, view]);
}
