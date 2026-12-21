export type OverviewKey = "students" | "supervisors" | "projects" | "proposals" | "assignments";
const listeners = new Set<(keys: OverviewKey[]) => void>();
export function watchChanges(listener: (keys: OverviewKey[]) => void) {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}
export function recordsChanged(...keys: OverviewKey[]) {
  for (const listener of listeners) listener(keys);
}
