import { useEffect, useRef } from "react";
import { RecordLink } from "@/components/layout/RecordLink";
import { supervisorName } from "@/features/projects/hooks/useAssigned";
import { submissionsContent as c } from "../content/submissions.content";
import type { SubmissionRecord } from "../types/submissions.types";
import { uploaded } from "../hooks/useSubmissions";

export function SubmissionDetail({
  item,
  rows,
  close,
  choose,
}: {
  item: SubmissionRecord;
  rows: SubmissionRecord[];
  close: () => void;
  choose: (id: number) => void;
}) {
  const dialog = useRef<HTMLDialogElement>(null);
  useEffect(() => {
    dialog.current?.showModal();
  }, []);
  const p = item.project;
  const versions = rows
    .filter((r) => r.projectId === item.projectId && r.milestoneId === item.milestoneId)
    .sort((a, b) => b.version - a.version);
  return (
    <dialog
      ref={dialog}
      className="portal-help file-inspector"
      aria-labelledby="file-heading"
      data-backdrop-close
      onClose={close}
    >
      <header>
        <div>
          <h2 id="file-heading">
            {item.title} · {c.version(item.version)}
          </h2>
          <small>
            <c.icons.file size={16} aria-hidden />
            {item.fileName} · {c.fileSize(item.fileSizeBytes)}
          </small>
        </div>
        <button
          className="portal-icon"
          aria-label={c.close}
          onClick={() => dialog.current?.close()}
        >
          <c.icons.close size={18} aria-hidden />
        </button>
      </header>
      <dl>
        <div>
          <dt>{c.project}</dt>
          <dd>
            <RecordLink to={"/admin/projects/" + p.projectId}>
              {p.title}
              <c.icons.open size={15} aria-hidden />
            </RecordLink>{" "}
            · {p.team.name} ({p.team.teamCode})
          </dd>
        </div>
        <div>
          <dt>{c.supervisor}</dt>
          <dd>
            <RecordLink to={"/admin/supervisors?detail=" + p.supervisor.supervisorId}>
              {supervisorName(p)}
              <c.icons.open size={15} aria-hidden />
            </RecordLink>
          </dd>
        </div>
        <div>
          <dt>{c.uploaded}</dt>
          <dd>
            <time dateTime={item.submittedAt}>{uploaded(item.submittedAt)}</time>
          </dd>
        </div>
        <div>
          <dt>{c.deadline}</dt>
          <dd className="deadline-value">
            <time dateTime={item.dueAt}>{uploaded(item.dueAt)}</time>
            {item.isLate && <span data-state="late">{c.late}</span>}
          </dd>
        </div>
        <div>
          <dt>{c.uploadStatus}</dt>
          <dd>{item.status}</dd>
        </div>
        <div>
          <dt>{c.review}</dt>
          <dd>
            <span data-state={item.review}>{c.reviews[item.review]}</span>
          </dd>
        </div>
      </dl>
      {versions.length > 1 ? (
        <section>
          <h3>
            <c.icons.history size={17} aria-hidden />
            {c.versions}
          </h3>
          {versions.map((v) => (
            <button
              key={v.submissionId}
              className="version-option"
              aria-pressed={item.submissionId === v.submissionId}
              onClick={() => choose(v.submissionId)}
            >
              <span>
                <strong>{c.version(v.version)}</strong> ·{" "}
                {v.isLatest ? c.current : c.previousVersion}
                <small>{uploaded(v.submittedAt)}</small>
              </span>
              <span className="version-badges">
                {v.isLate && <span data-state="late">{c.late}</span>}
                <span>{c.reviews[v.review]}</span>
              </span>
            </button>
          ))}
        </section>
      ) : (
        <p>{c.single}</p>
      )}
      {item.history && (
        <RecordLink to={item.history}>
          {c.history}
          <c.icons.open size={16} aria-hidden />
        </RecordLink>
      )}
    </dialog>
  );
}
