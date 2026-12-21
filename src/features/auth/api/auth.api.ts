import type { PreviewResult, RecoveryValues } from "../types/auth.types";
import { connected } from "@/lib/api/api-client";
import { recoveryCopy } from "../content/recovery.content";

// Simulation only. The current identity controller has no password recovery endpoint.
export async function requestPasswordRecovery(_values: RecoveryValues): Promise<PreviewResult> {
  void _values;
  if (connected) throw new Error(recoveryCopy.liveUnavailable);
  return { mode: "preview", message: recoveryCopy.previewResult };
}
