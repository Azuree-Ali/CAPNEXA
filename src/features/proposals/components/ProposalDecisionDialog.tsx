import { useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { adminAssignmentsPath } from "@/config/navigation";
import { ApiHttpError, connected } from "@/lib/api/api-client";
import { saveProposalDecision } from "../hooks/proposalDecision";
import { manualProposalReview as copy } from "../content/manualProposalReview.content";
import type {
  AdminProposalDetailDto,
  ProposalComparisonItemDto,
  ProposalDecision,
  RejectionReason,
} from "../types/proposals.types";

const maxReasonLength = 2000;

export function ProposalDecisionDialog({
  action,
  proposal,
  archiveRead,
  selectedProjects,
  onDismiss,
  onRejected,
}: {
  action: ProposalDecision;
  proposal: AdminProposalDetailDto;
  archiveRead: boolean;
  selectedProjects: readonly ProposalComparisonItemDto[];
  onDismiss: () => void;
  onRejected: () => void;
}) {
  const navigate = useNavigate();
  const dialog = useRef<HTMLDialogElement>(null);
  const request = useRef<AbortController>(null);
  const [reason, setReason] = useState<RejectionReason | "">("");
  const [notes, setNotes] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const rejecting = action === "reject";
  const note = notes.trim();
  const needsNotes = reason === "other" && !note;
  const references = selectedProjects.map(({ projectId }) => `#${projectId}`).join(", ");
  const text =
    rejecting && reason
      ? [
          `${copy.rejectionReasonLabel}: ${copy.rejectionReasons[reason]}.`,
          references && `${copy.selectedReferences}: ${references}.`,
          note && `${copy.additionalNotes}: ${note}`,
        ]
          .filter(Boolean)
          .join(" ")
      : note;
  const overLimit = text.length > maxReasonLength;
  const Icon = copy.actionIcons[action];
  const CloseIcon = copy.closeIcon;

  useEffect(() => {
    const element = dialog.current;
    if (element && !element.open) element.showModal();
    return () => request.current?.abort();
  }, []);

  async function confirm() {
    if (request.current || overLimit || (rejecting && (!reason || needsNotes))) return;
    const abort = new AbortController();
    request.current = abort;
    setBusy(true);
    setError("");
    try {
      // [BACKEND-API] PUT /api/Admin/ProjectProposals/{projectId}/review. ReviewProjectProposalDto -> AdminProposalDetailDto.
      await saveProposalDecision(action, proposal.projectId, text, abort.signal);
      if (abort.signal.aborted) return;
      dialog.current?.close();
      if (rejecting) onRejected();
      else navigate(adminAssignmentsPath);
    } catch (cause: unknown) {
      if (!abort.signal.aborted)
        setError(
          cause instanceof ApiHttpError && cause.status < 500 ? cause.message : copy.saveError,
        );
    } finally {
      request.current = null;
      if (!abort.signal.aborted) setBusy(false);
    }
  }

  return (
    <dialog
      className="info-dialog operation-dialog proposal-decision-dialog"
      ref={dialog}
      aria-labelledby="proposal-modal-title"
      aria-describedby="proposal-modal-description"
      onClose={onDismiss}
      onCancel={(event) => {
        if (request.current) event.preventDefault();
      }}
    >
      <form
        aria-busy={busy}
        onSubmit={(event) => {
          event.preventDefault();
          void confirm();
        }}
      >
        <div className="operation-dialog-head">
          <div className="operation-dialog-title">
            <span className="operation-dialog-icon" data-action={action} aria-hidden="true">
              <Icon size={20} strokeWidth={1.75} />
            </span>
            <h2 id="proposal-modal-title">{copy[action]}</h2>
          </div>
          <button
            type="button"
            className="dialog-close"
            disabled={busy}
            aria-label={copy.close}
            onClick={() => dialog.current?.close()}
          >
            <CloseIcon size={18} aria-hidden="true" />
          </button>
        </div>
        <div id="proposal-modal-description" className="proposal-modal-summary">
          <strong>{proposal.title}</strong>
          <p>{rejecting ? copy.rejectionDescription : copy.approvalDescription}</p>
          {!rejecting && <p>{archiveRead ? copy.archiveReviewed : copy.archiveNotReviewed}</p>}
          {references && (
            <p>
              {copy.selectedReferences} · {references}
            </p>
          )}
          {!connected && <small>{copy.demo}</small>}
        </div>
        {rejecting && (
          <label>
            {copy.rejectionReasonLabel}
            <select
              value={reason}
              disabled={busy}
              required
              onChange={(event) => {
                const next = event.target.value;
                if (isRejectionReason(next) || next === "") setReason(next);
              }}
            >
              <option value="" disabled hidden>
                {copy.selectReason}
              </option>
              {Object.entries(copy.rejectionReasons).map(([value, label]) => (
                <option key={value} value={value}>
                  {label}
                </option>
              ))}
            </select>
          </label>
        )}
        {rejecting && reason && (
          <small className="proposal-selected-reason">{copy.rejectionReasons[reason]}</small>
        )}
        <label>
          {rejecting ? copy.additionalNotes : copy.optionalNote}
          <textarea
            rows={3}
            maxLength={maxReasonLength}
            value={notes}
            disabled={busy}
            required={rejecting && reason === "other"}
            aria-invalid={(rejecting && needsNotes) || overLimit}
            aria-describedby={
              (rejecting && needsNotes) || overLimit ? "proposal-note-error" : undefined
            }
            onChange={(event) => setNotes(event.target.value)}
          />
        </label>
        {((rejecting && needsNotes) || overLimit) && (
          <p id="proposal-note-error" className="operation-error" role="status">
            {needsNotes ? copy.requiredNotes : copy.notesLimit}
          </p>
        )}
        {error && (
          <p className="operation-error" role="alert">
            {error}
          </p>
        )}
        {busy && <p role="status">{copy.saving}</p>}
        <div className="operation-actions">
          <button type="button" disabled={busy} onClick={() => dialog.current?.close()}>
            {copy.cancel}
          </button>
          <button
            type="submit"
            data-action={action}
            disabled={busy || overLimit || (rejecting && (!reason || needsNotes))}
          >
            {copy.confirm}
          </button>
        </div>
      </form>
    </dialog>
  );
}

function isRejectionReason(value: string): value is RejectionReason {
  return Object.hasOwn(copy.rejectionReasons, value);
}
