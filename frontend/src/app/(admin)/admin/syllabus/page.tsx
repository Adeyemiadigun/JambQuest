"use client";

import { useEffect, useRef, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  ArrowSquareOut,
  BookOpenText,
  CheckCircle,
  GitBranch,
  Plus,
  Sparkle,
  SpinnerGap,
  Trash,
  WarningCircle,
} from "@phosphor-icons/react";
import { adminApi } from "@/lib/api/admin";
import { prerequisitesApi } from "@/lib/api/learning";
import type { StudyNoteJobDto, StudyNoteReviewItemDto } from "@/types/api";
import { syllabusApi } from "@/lib/api/syllabus";
import { ApiError } from "@/lib/api/client";
import { queryKeys } from "@/lib/query-keys";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { PageReveal } from "@/components/shared/motion";
import { EmptyState, ErrorState, SkeletonBlock } from "@/components/shared/states";

interface SuggestedVideoCandidate {
  title: string;
  url: string;
  channel?: string;
}

/**
 * `suggestedVideosJson` is a JSON string written by the generation pipeline
 * (array of `{ title, url, channel, relevanceScore }`, camelCase). Parse
 * defensively: malformed JSON or unexpected entries yield no videos rather
 * than breaking the admin page.
 */
function parseSuggestedVideos(
  json: string | null | undefined
): SuggestedVideoCandidate[] {
  if (!json) return [];

  try {
    const parsed: unknown = JSON.parse(json);
    if (!Array.isArray(parsed)) return [];

    const videos: SuggestedVideoCandidate[] = [];
    for (const entry of parsed) {
      if (!entry || typeof entry !== "object") continue;
      const candidate = entry as Record<string, unknown>;
      const url = candidate.url ?? candidate.videoUrl;
      if (typeof url !== "string" || url.trim() === "") continue;
      // Defense in depth: never render a non-HTTPS href from parsed JSON.
      if (!url.startsWith("https://")) continue;
      videos.push({
        title:
          typeof candidate.title === "string" && candidate.title.trim() !== ""
            ? candidate.title
            : url,
        url,
        channel:
          typeof candidate.channel === "string" && candidate.channel.trim() !== ""
            ? candidate.channel
            : undefined,
      });
    }
    return videos;
  } catch {
    return [];
  }
}

interface ParsedBreakdown {
  scoreLines: string[];
  criticismLines: string[];
}

function scoreLinesFromMap(map: Record<string, unknown>): string[] {
  const lines: string[] = [];
  for (const [key, value] of Object.entries(map)) {
    if (typeof value === "number" || typeof value === "string") {
      lines.push(`${key}: ${value}`);
    }
  }
  return lines;
}

/**
 * `aiGradeBreakdownJson` is a JSON string holding the verifier breakdown.
 * The generation pipeline serializes `{ scores: { dimension: score },
 * criticisms: [...] }` using the final grade's criticisms; the older flat
 * per-dimension map (`{ "accuracy": 30, ... }`) persisted before criticisms
 * were stored is still accepted, as is an array of strings defensively.
 * Malformed JSON yields no lines so the section stays hidden.
 */
function parseBreakdown(json: string | null | undefined): ParsedBreakdown {
  const empty: ParsedBreakdown = { scoreLines: [], criticismLines: [] };
  if (!json) return empty;

  try {
    const parsed: unknown = JSON.parse(json);

    if (Array.isArray(parsed)) {
      return {
        scoreLines: [],
        criticismLines: parsed.filter(
          (entry): entry is string =>
            typeof entry === "string" && entry.trim() !== ""
        ),
      };
    }

    if (parsed && typeof parsed === "object") {
      const record = parsed as Record<string, unknown>;
      const criticismLines = Array.isArray(record.criticisms)
        ? record.criticisms.filter(
            (entry): entry is string =>
              typeof entry === "string" && entry.trim() !== ""
          )
        : [];

      const scores = record.scores;
      if (scores && typeof scores === "object" && !Array.isArray(scores)) {
        return {
          scoreLines: scoreLinesFromMap(scores as Record<string, unknown>),
          criticismLines,
        };
      }

      // Old flat shape: dimension scores at the top level.
      return { scoreLines: scoreLinesFromMap(record), criticismLines };
    }

    return empty;
  } catch {
    return empty;
  }
}

function isActiveJobStatus(status: string): boolean {
  const normalized = status.trim().toLowerCase();
  return normalized === "queued" || normalized === "running";
}

function jobStatusLine(job: StudyNoteJobDto): string {
  const status = job.status.trim().toLowerCase();
  if (status === "queued") return "Generation queued. This can take a minute.";
  if (status === "running") return "Generation in progress. This can take a minute.";
  if (status === "completed") {
    return job.finalScore != null
      ? `Last generation completed (score ${job.finalScore}/100).`
      : "Last generation completed.";
  }
  if (status === "failed") {
    return job.error ? `Last generation failed: ${job.error}` : "Last generation failed.";
  }
  return `Last generation status: ${job.status}.`;
}

export default function AdminSyllabusPage() {
  const queryClient = useQueryClient();

  const [subjectId, setSubjectId] = useState<number | "">("");
  const [topicId, setTopicId] = useState<number | "">("");
  const [prereqTopicId, setPrereqTopicId] = useState<number | "">("");
  const [strength, setStrength] = useState("3");

  // Study note form state
  const [noteTitle, setNoteTitle] = useState("");
  const [noteContent, setNoteContent] = useState("");
  const [keyConcepts, setKeyConcepts] = useState("");
  const [keyFormulas, setKeyFormulas] = useState("");
  const [workedExample, setWorkedExample] = useState("");
  const [videoUrl, setVideoUrl] = useState("");

  const [notice, setNotice] = useState<string | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  const [aiNotConfiguredDetail, setAiNotConfiguredDetail] = useState<string | null>(null);

  const noteEditorRef = useRef<HTMLElement | null>(null);
  const hadActiveJobRef = useRef(false);
  const prevTopicIdRef = useRef<number | null>(null);

  const syllabusQuery = useQuery({
    queryKey: queryKeys.syllabus,
    queryFn: () => syllabusApi.getSyllabus(),
    staleTime: 60_000,
  });

  const subjects = syllabusQuery.data ?? [];
  const activeSubject =
    subjects.find((s) => s.id === subjectId) ?? subjects[0] ?? null;
  const topics = activeSubject?.topics ?? [];
  const activeTopic =
    topics.find((t) => t.id === topicId) ?? topics[0] ?? null;
  const activeTopicId = activeTopic?.id ?? null;

  const prerequisitesQuery = useQuery({
    queryKey: queryKeys.topicPrerequisites(activeTopicId ?? 0),
    queryFn: () => prerequisitesApi.getForTopic(activeTopicId!),
    enabled: Boolean(activeTopicId),
  });

  // Admin read returns the note in any status (draft / needs_review included),
  // unlike the student published-only GET, so AI drafts stay editable here.
  const studyNoteQuery = useQuery({
    queryKey: queryKeys.studyNote(activeTopicId ?? 0),
    queryFn: async () => {
      try {
        return await adminApi.getAdminStudyNote(activeTopicId!);
      } catch (err) {
        if (err instanceof ApiError && err.status === 404) {
          return null;
        }
        throw err;
      }
    },
    enabled: Boolean(activeTopicId),
    retry: false,
  });

  const reviewQueueQuery = useQuery({
    queryKey: queryKeys.studyNoteReview(1),
    queryFn: () => adminApi.getStudyNoteReviewQueue(1, 20),
    retry: false,
  });

  // Poll only while a job for this topic is queued/running; stop on terminal
  // states and on error so a failed poll never loops forever.
  const jobsQuery = useQuery({
    queryKey: queryKeys.studyNoteJobs(activeTopicId),
    queryFn: () => adminApi.getStudyNoteJobs({ topicId: activeTopicId }),
    enabled: Boolean(activeTopicId),
    retry: false,
    refetchInterval: (query) => {
      if (query.state.status === "error" || query.state.error) return false;
      const items = query.state.data?.items ?? [];
      return items.some((job) => isActiveJobStatus(job.status)) ? 5000 : false;
    },
  });

  const reviewItems = reviewQueueQuery.data?.items ?? [];
  const jobs = jobsQuery.data?.items ?? [];
  const latestJob = jobs[0] ?? null;
  const hasActiveJob = jobs.some((job) => isActiveJobStatus(job.status));
  const noteBreakdown = parseBreakdown(studyNoteQuery.data?.aiGradeBreakdownJson);

  // When the last active job finishes, refresh the note and review queue so
  // the generated draft (and its routing) appears without a manual reload.
  useEffect(() => {
    if (!jobsQuery.data) return;
    if (prevTopicIdRef.current !== activeTopicId) {
      prevTopicIdRef.current = activeTopicId;
      hadActiveJobRef.current = hasActiveJob;
      return;
    }
    if (hadActiveJobRef.current && !hasActiveJob) {
      hadActiveJobRef.current = false;
      if (activeTopicId) {
        void queryClient.invalidateQueries({
          queryKey: queryKeys.studyNote(activeTopicId),
        });
      }
      void queryClient.invalidateQueries({
        queryKey: queryKeys.studyNoteReview(1),
      });
      return;
    }
    hadActiveJobRef.current = hasActiveJob;
  }, [jobsQuery.data, hasActiveJob, activeTopicId, queryClient]);

  useEffect(() => {
    if (!activeTopic) return;
    if (studyNoteQuery.data) {
      setNoteTitle(studyNoteQuery.data.title);
      setNoteContent(studyNoteQuery.data.content);
      setKeyConcepts(studyNoteQuery.data.keyConcepts ?? "");
      setKeyFormulas(studyNoteQuery.data.keyFormulas ?? "");
      setWorkedExample(studyNoteQuery.data.workedExample ?? "");
      setVideoUrl(studyNoteQuery.data.videoUrl ?? "");
    } else if (studyNoteQuery.isFetched) {
      setNoteTitle(activeTopic.name);
      setNoteContent("");
      setKeyConcepts("");
      setKeyFormulas("");
      setWorkedExample("");
      setVideoUrl("");
    }
  }, [activeTopic, studyNoteQuery.data, studyNoteQuery.isFetched]);

  const addPrereqMutation = useMutation({
    mutationFn: () =>
      adminApi.createPrerequisite({
        topicId: activeTopicId!,
        prerequisiteTopicId: Number(prereqTopicId),
        strength: Number(strength),
      }),
    onSuccess: () => {
      setFormError(null);
      setNotice("Prerequisite edge added.");
      setPrereqTopicId("");
      if (activeTopicId) {
        queryClient.invalidateQueries({
          queryKey: queryKeys.topicPrerequisites(activeTopicId),
        });
      }
    },
    onError: (err) => {
      setNotice(null);
      setFormError(
        err instanceof ApiError
          ? err.detail
          : "Could not add prerequisite edge."
      );
    },
  });

  const deletePrereqMutation = useMutation({
    mutationFn: ({
      tId,
      pId,
    }: {
      tId: number;
      pId: number;
    }) => adminApi.deletePrerequisite(tId, pId),
    onSuccess: () => {
      setFormError(null);
      setNotice("Prerequisite edge removed.");
      if (activeTopicId) {
        queryClient.invalidateQueries({
          queryKey: queryKeys.topicPrerequisites(activeTopicId),
        });
      }
    },
    onError: (err) => {
      setNotice(null);
      setFormError(
        err instanceof ApiError
          ? err.detail
          : "Could not remove prerequisite edge."
      );
    },
  });

  const saveNoteMutation = useMutation({
    mutationFn: () =>
      adminApi.upsertStudyNote(activeTopicId!, {
        title: noteTitle.trim(),
        content: noteContent.trim(),
        keyConcepts: keyConcepts.trim() || null,
        keyFormulas: keyFormulas.trim() || null,
        workedExample: workedExample.trim() || null,
        videoUrl: videoUrl.trim() || null,
      }),
    onSuccess: () => {
      setFormError(null);
      setNotice(`Study note saved for ${activeTopic?.name ?? "topic"}.`);
      if (activeTopicId) {
        queryClient.invalidateQueries({
          queryKey: queryKeys.studyNote(activeTopicId),
        });
      }
      // Saving publishes server-side, so the note leaves the review queue.
      void queryClient.invalidateQueries({
        queryKey: queryKeys.studyNoteReview(1),
      });
    },
    onError: (err) => {
      setNotice(null);
      setFormError(
        err instanceof ApiError ? err.detail : "Could not save study note."
      );
    },
  });

  const generateMutation = useMutation({
    mutationFn: () => adminApi.generateStudyNote(activeTopicId!),
    onSuccess: () => {
      setFormError(null);
      setNotice(`Generation queued for ${activeTopic?.name ?? "topic"}.`);
      // The job completes asynchronously; the terminal-transition effect
      // refreshes the note and queue once polling sees it finish.
      hadActiveJobRef.current = true;
      if (activeTopicId) {
        void queryClient.invalidateQueries({
          queryKey: queryKeys.studyNoteJobs(activeTopicId),
        });
        void queryClient.invalidateQueries({
          queryKey: queryKeys.studyNote(activeTopicId),
        });
      }
    },
    onError: (err) => {
      const detail =
        err instanceof ApiError ? err.detail : "Could not start generation.";
      // AiNotConfigured surfaces only as error detail text; latch it so the
      // generate action stays disabled with that detail as its tooltip.
      if (err instanceof ApiError && /not configured/i.test(detail)) {
        setAiNotConfiguredDetail(detail);
      }
      setNotice(null);
      setFormError(detail);
    },
  });

  const reviewMutation = useMutation({
    mutationFn: (variables: { topicId: number; action: "approve" | "reject" }) =>
      adminApi.reviewStudyNote(variables.topicId, { action: variables.action }),
    onSuccess: (_data, variables) => {
      setFormError(null);
      setNotice(
        variables.action === "approve"
          ? "Study note approved and published."
          : "Study note rejected and moved to draft."
      );
      void queryClient.invalidateQueries({
        queryKey: queryKeys.studyNoteReview(1),
      });
      void queryClient.invalidateQueries({
        queryKey: queryKeys.studyNote(variables.topicId),
      });
    },
    onError: (err) => {
      setNotice(null);
      setFormError(
        err instanceof ApiError ? err.detail : "Could not update the review decision."
      );
    },
  });

  function handleEditReviewItem(item: StudyNoteReviewItemDto) {
    for (const subject of subjects) {
      if (subject.topics.some((t) => t.id === item.topicId)) {
        setSubjectId(subject.id);
        setTopicId(item.topicId);
        break;
      }
    }
    setNotice(null);
    setFormError(null);
    setAiNotConfiguredDetail(null);
    try {
      noteEditorRef.current?.scrollIntoView?.({ block: "start" });
    } catch {
      // Scrolling is a nicety only; never let it break the edit flow.
    }
  }

  function handleAddPrerequisite(e: React.FormEvent) {
    e.preventDefault();
    if (!activeTopicId || !prereqTopicId) return;
    if (Number(prereqTopicId) === activeTopicId) {
      setFormError("A topic cannot be a prerequisite of itself.");
      return;
    }
    addPrereqMutation.mutate();
  }

  function handleSaveNote(e: React.FormEvent) {
    e.preventDefault();
    if (!activeTopicId) return;
    if (!noteTitle.trim() || !noteContent.trim()) {
      setFormError("Study note title and content are required.");
      return;
    }
    saveNoteMutation.mutate();
  }

  const allTopicsFlat = subjects.flatMap((s) =>
    s.topics.map((t) => ({ ...t, subjectName: s.name }))
  );

  return (
    <PageReveal className="space-y-6">
      <header className="border-b border-[var(--color-border-hairline)] pb-5">
        <p className="font-mono-tabular text-xs uppercase tracking-wider text-[var(--color-accent-ink)]">
          Curriculum graph & content
        </p>
        <h1 className="font-display mt-1 text-3xl font-medium tracking-tight text-[var(--color-text-primary)]">
          Prerequisites & study notes
        </h1>
        <p className="mt-1.5 max-w-2xl text-sm text-[var(--color-text-secondary)]">
          Define prerequisite links between topics (driving weak-foundation
          diagnostics) and maintain topic-level study notes.
        </p>
      </header>

      {syllabusQuery.isLoading ? (
        <SkeletonBlock className="h-64 w-full" />
      ) : syllabusQuery.isError ? (
        <ErrorState
          title="Could not load syllabus"
          message="Verify your API connection and retry."
          onRetry={() => syllabusQuery.refetch()}
        />
      ) : subjects.length === 0 ? (
        <EmptyState
          title="No syllabus topics yet"
          description="Import a question bank JSON file first to populate subjects and topics."
        />
      ) : (
        <>
          {/* Topic Selector Bar */}
          <div className="grid grid-cols-1 gap-4 rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-5 sm:grid-cols-2">
            <div>
              <label
                htmlFor="admin-subject-select"
                className="mb-1.5 block text-xs font-medium text-[var(--color-text-secondary)]"
              >
                Subject
              </label>
              <select
                id="admin-subject-select"
                value={activeSubject?.id ?? ""}
                onChange={(e) => {
                  const nextSubj = Number(e.target.value);
                  setSubjectId(nextSubj);
                  const found = subjects.find((s) => s.id === nextSubj);
                  setTopicId(found?.topics[0]?.id ?? "");
                  setNotice(null);
                  setFormError(null);
                  setAiNotConfiguredDetail(null);
                }}
                className="h-10 w-full rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] px-3 text-sm text-[var(--color-text-primary)]"
              >
                {subjects.map((s) => (
                  <option key={s.id} value={s.id}>
                    {s.name} ({s.topics.length} topics)
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label
                htmlFor="admin-topic-select"
                className="mb-1.5 block text-xs font-medium text-[var(--color-text-secondary)]"
              >
                Topic
              </label>
              <select
                id="admin-topic-select"
                value={activeTopic?.id ?? ""}
                onChange={(e) => {
                  setTopicId(Number(e.target.value));
                  setNotice(null);
                  setFormError(null);
                  setAiNotConfiguredDetail(null);
                }}
                className="h-10 w-full rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] px-3 text-sm text-[var(--color-text-primary)]"
              >
                {topics.map((t) => (
                  <option key={t.id} value={t.id}>
                    {t.name} ({t.questionCount} Qs)
                  </option>
                ))}
              </select>
            </div>
          </div>

          {notice ? (
            <div
              role="status"
              className="flex items-center justify-between gap-2 rounded-[var(--radius-control)] border border-[var(--color-status-pass)]/25 bg-[var(--color-status-pass-bg)] px-4 py-3 text-sm text-[var(--color-status-pass)]"
            >
              <span className="inline-flex items-center gap-2">
                <CheckCircle size={18} weight="regular" />
                <span>{notice}</span>
              </span>
              <button
                type="button"
                onClick={() => setNotice(null)}
                className="text-xs underline"
              >
                Dismiss
              </button>
            </div>
          ) : null}

          {formError ? (
            <div
              role="alert"
              className="flex items-center gap-2 rounded-[var(--radius-control)] border border-[var(--color-status-fail)]/25 bg-[var(--color-status-fail-bg)] px-4 py-3 text-sm text-[var(--color-status-fail)]"
            >
              <WarningCircle size={18} weight="regular" className="shrink-0" />
              <span>{formError}</span>
            </div>
          ) : null}

          {/* Review Queue */}
          <section
            aria-label="Review queue"
            className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-5"
          >
            <div className="flex items-center justify-between border-b border-[var(--color-border-hairline)] pb-3">
              <div>
                <h2 className="text-base font-medium text-[var(--color-text-primary)]">
                  Review queue
                </h2>
                <p className="mt-0.5 text-xs text-[var(--color-text-secondary)]">
                  Graded AI drafts awaiting your decision. Approve publishes the
                  note; reject returns it to draft. Edit loads it into the form
                  below (saving publishes).
                </p>
              </div>
              <span className="font-mono-tabular shrink-0 text-xs text-[var(--color-text-muted)]">
                {reviewQueueQuery.data?.totalCount ?? reviewItems.length} awaiting review
              </span>
            </div>

            {reviewQueueQuery.isLoading ? (
              <SkeletonBlock className="mt-4 h-24 w-full" />
            ) : reviewQueueQuery.isError ? (
              <div className="mt-4 flex flex-wrap items-center justify-between gap-3">
                <p role="alert" className="text-sm text-[var(--color-status-fail)]">
                  {reviewQueueQuery.error instanceof ApiError
                    ? reviewQueueQuery.error.detail
                    : "Could not load the review queue."}
                </p>
                <Button
                  type="button"
                  variant="secondary"
                  size="sm"
                  onClick={() => void reviewQueueQuery.refetch()}
                >
                  Retry
                </Button>
              </div>
            ) : reviewItems.length === 0 ? (
              <p className="mt-4 rounded-[4px] border border-dashed border-[var(--color-border-strong)] p-4 text-center text-xs text-[var(--color-text-muted)]">
                No notes awaiting review.
              </p>
            ) : (
              <ul className="mt-4 space-y-3">
                {reviewItems.map((item) => {
                  const breakdown = parseBreakdown(item.aiGradeBreakdownJson);
                  const videos = parseSuggestedVideos(item.suggestedVideosJson);
                  const isBusy =
                    reviewMutation.isPending &&
                    reviewMutation.variables?.topicId === item.topicId;
                  return (
                    <li
                      key={item.topicId}
                      className="space-y-2.5 rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] px-4 py-3"
                    >
                      <div className="flex flex-wrap items-start justify-between gap-2">
                        <div className="min-w-0">
                          <p className="truncate text-sm font-medium text-[var(--color-text-primary)]">
                            {item.title}
                          </p>
                          <p className="font-mono-tabular text-[11px] text-[var(--color-text-muted)]">
                            {`${item.subjectName} - ${item.topicName} - ${item.status}`}
                          </p>
                          <p className="font-mono-tabular text-[11px] text-[var(--color-text-secondary)]">
                            {`AI grade: ${item.aiGrade != null ? `${item.aiGrade}/100` : "not graded"}`}
                          </p>
                        </div>
                        <div className="flex shrink-0 flex-wrap gap-2">
                          <Button
                            type="button"
                            size="sm"
                            disabled={isBusy}
                            onClick={() =>
                              reviewMutation.mutate({ topicId: item.topicId, action: "approve" })
                            }
                          >
                            Approve
                          </Button>
                          <Button
                            type="button"
                            variant="danger"
                            size="sm"
                            disabled={isBusy}
                            onClick={() =>
                              reviewMutation.mutate({ topicId: item.topicId, action: "reject" })
                            }
                          >
                            Reject
                          </Button>
                          <Button
                            type="button"
                            variant="secondary"
                            size="sm"
                            disabled={isBusy}
                            onClick={() => handleEditReviewItem(item)}
                          >
                            Edit
                          </Button>
                        </div>
                      </div>

                      {breakdown.scoreLines.length > 0 ? (
                        <div>
                          <h3 className="font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-text-muted)]">
                            Grade breakdown
                          </h3>
                          <ul className="mt-1 space-y-0.5">
                            {breakdown.scoreLines.map((line, index) => (
                              <li
                                key={`${item.topicId}-${line}-${index}`}
                                className="font-mono-tabular text-xs text-[var(--color-text-secondary)]"
                              >
                                {line}
                              </li>
                            ))}
                          </ul>
                        </div>
                      ) : null}

                      {breakdown.criticismLines.length > 0 ? (
                        <div>
                          <h3 className="font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-text-muted)]">
                            Criticisms
                          </h3>
                          <ul className="mt-1 space-y-0.5">
                            {breakdown.criticismLines.map((line, index) => (
                              <li
                                key={`${item.topicId}-criticism-${line}-${index}`}
                                className="text-xs text-[var(--color-text-secondary)]"
                              >
                                {line}
                              </li>
                            ))}
                          </ul>
                        </div>
                      ) : null}

                      {videos.length > 0 ? (
                        <div>
                          <h3 className="font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-text-muted)]">
                            Suggested videos
                          </h3>
                          <ul className="mt-1 space-y-1">
                            {videos.map((video) => (
                              <li key={video.url}>
                                <a
                                  href={video.url}
                                  target="_blank"
                                  rel="noreferrer"
                                  className="inline-flex min-h-[36px] items-center gap-2 rounded-[4px] border border-[var(--color-border-strong)] px-3 text-xs font-medium text-[var(--color-accent-ink)] transition-colors hover:bg-[var(--color-accent-tint)]"
                                >
                                  <span>
                                    {video.channel
                                      ? `${video.title} - ${video.channel}`
                                      : video.title}
                                  </span>
                                  <ArrowSquareOut size={14} weight="regular" />
                                </a>
                              </li>
                            ))}
                          </ul>
                        </div>
                      ) : null}
                    </li>
                  );
                })}
              </ul>
            )}
          </section>

          <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
            {/* Prerequisites DAG Column */}
            <section className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-5 lg:col-span-5">
              <div className="flex items-center justify-between border-b border-[var(--color-border-hairline)] pb-3">
                <div>
                  <h2 className="text-base font-medium text-[var(--color-text-primary)]">
                    Prerequisite foundations
                  </h2>
                  <p className="mt-0.5 text-xs text-[var(--color-text-secondary)]">
                    Topics a student should master before{" "}
                    <strong>{activeTopic?.name}</strong>.
                  </p>
                </div>
                <GitBranch
                  size={18}
                  weight="regular"
                  className="text-[var(--color-accent-ink)]"
                />
              </div>

              <div className="mt-4 space-y-2">
                {prerequisitesQuery.isLoading ? (
                  <SkeletonBlock className="h-20 w-full" />
                ) : (prerequisitesQuery.data?.length ?? 0) === 0 ? (
                  <p className="rounded-[4px] border border-dashed border-[var(--color-border-strong)] p-4 text-center text-xs text-[var(--color-text-muted)]">
                    No prerequisite topics linked yet.
                  </p>
                ) : (
                  prerequisitesQuery.data!.map((edge) => (
                    <div
                      key={`${edge.topicId}-${edge.prerequisiteTopicId}`}
                      className="flex items-center justify-between gap-2 rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] px-3 py-2.5"
                    >
                      <div className="min-w-0">
                        <p className="truncate text-sm font-medium text-[var(--color-text-primary)]">
                          {edge.prerequisiteTopicName}
                        </p>
                        <p className="font-mono-tabular text-[11px] text-[var(--color-text-muted)]">
                          Strength {edge.strength}/5
                        </p>
                      </div>
                      <button
                        type="button"
                        aria-label={`Remove ${edge.prerequisiteTopicName}`}
                        disabled={deletePrereqMutation.isPending}
                        onClick={() =>
                          deletePrereqMutation.mutate({
                            tId: edge.topicId,
                            pId: edge.prerequisiteTopicId,
                          })
                        }
                        className="inline-flex h-8 w-8 shrink-0 items-center justify-center rounded-[4px] text-[var(--color-text-muted)] hover:bg-[var(--color-status-fail-bg)] hover:text-[var(--color-status-fail)]"
                      >
                        <Trash size={15} weight="regular" />
                      </button>
                    </div>
                  ))
                )}
              </div>

              {/* Add Edge Form */}
              <form
                onSubmit={handleAddPrerequisite}
                className="mt-5 space-y-3 border-t border-[var(--color-border-hairline)] pt-4"
              >
                <div>
                  <label
                    htmlFor="prereq-select"
                    className="mb-1 block text-xs font-medium text-[var(--color-text-secondary)]"
                  >
                    Add prerequisite topic
                  </label>
                  <select
                    id="prereq-select"
                    value={prereqTopicId}
                    onChange={(e) =>
                      setPrereqTopicId(
                        e.target.value ? Number(e.target.value) : ""
                      )
                    }
                    className="h-10 w-full rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] px-3 text-sm text-[var(--color-text-primary)]"
                  >
                    <option value="">Select a foundation topic...</option>
                    {allTopicsFlat
                      .filter((t) => t.id !== activeTopicId)
                      .map((t) => (
                        <option key={t.id} value={t.id}>
                          {t.subjectName} — {t.name}
                        </option>
                      ))}
                  </select>
                </div>

                <div>
                  <label
                    htmlFor="prereq-strength"
                    className="mb-1 flex justify-between text-xs font-medium text-[var(--color-text-secondary)]"
                  >
                    <span>Dependency strength (1–5)</span>
                    <span className="font-mono-tabular text-[var(--color-text-muted)]">
                      {strength}/5
                    </span>
                  </label>
                  <input
                    id="prereq-strength"
                    type="range"
                    min="1"
                    max="5"
                    value={strength}
                    onChange={(e) => setStrength(e.target.value)}
                    className="w-full accent-[var(--color-accent)]"
                  />
                </div>

                <Button
                  type="submit"
                  variant="secondary"
                  size="sm"
                  className="w-full"
                  disabled={!prereqTopicId || addPrereqMutation.isPending}
                >
                  {addPrereqMutation.isPending ? (
                    <SpinnerGap size={15} className="animate-spin" />
                  ) : (
                    <Plus size={15} weight="regular" />
                  )}
                  <span>Add prerequisite</span>
                </Button>
              </form>
            </section>

            {/* Study Note Editor Column */}
            <section
              ref={noteEditorRef}
              className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-5 lg:col-span-7"
            >
              <div className="flex items-center justify-between border-b border-[var(--color-border-hairline)] pb-3">
                <div>
                  <h2 className="text-base font-medium text-[var(--color-text-primary)]">
                    Topic study note
                  </h2>
                  <p className="mt-0.5 text-xs text-[var(--color-text-secondary)]">
                    Shown to students on the topic detail page and during review.
                  </p>
                </div>
                <BookOpenText
                  size={18}
                  weight="regular"
                  className="text-[var(--color-accent-ink)]"
                />
              </div>

              <div className="mt-4 space-y-2">
                <div className="flex flex-wrap items-center gap-3">
                  <Button
                    type="button"
                    variant="secondary"
                    size="sm"
                    disabled={
                      !activeTopicId ||
                      studyNoteQuery.isLoading ||
                      generateMutation.isPending ||
                      hasActiveJob ||
                      Boolean(aiNotConfiguredDetail)
                    }
                    title={aiNotConfiguredDetail ?? undefined}
                    onClick={() => generateMutation.mutate()}
                  >
                    {generateMutation.isPending ? (
                      <SpinnerGap size={15} className="animate-spin" />
                    ) : (
                      <Sparkle size={15} weight="regular" />
                    )}
                    <span>
                      {generateMutation.isPending
                        ? "Starting generation..."
                        : studyNoteQuery.data
                          ? "Regenerate"
                          : "Generate draft"}
                    </span>
                  </Button>
                  {latestJob ? (
                    <p
                      role="status"
                      className="text-xs text-[var(--color-text-secondary)]"
                    >
                      {jobStatusLine(latestJob)}
                    </p>
                  ) : null}
                </div>
                {jobsQuery.isError && jobsQuery.error instanceof ApiError ? (
                  <p
                    role="alert"
                    className="text-xs text-[var(--color-status-fail)]"
                  >
                    {jobsQuery.error.detail}
                  </p>
                ) : null}
              </div>

              {studyNoteQuery.data ? (
                <div className="mt-4 space-y-1.5 rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] p-3">
                  <p className="font-mono-tabular text-xs text-[var(--color-text-secondary)]">
                    {`Status: ${studyNoteQuery.data.status ?? "unknown"}`}
                  </p>
                  <p className="font-mono-tabular text-xs text-[var(--color-text-secondary)]">
                    {`AI grade: ${studyNoteQuery.data.aiGrade != null ? `${studyNoteQuery.data.aiGrade}/100` : "not graded"}`}
                  </p>
                  {studyNoteQuery.data.isAiGenerated ? (
                    <p className="text-xs text-[var(--color-text-muted)]">
                      AI-generated draft. Saving your edits publishes the note.
                    </p>
                  ) : null}
                  {noteBreakdown.scoreLines.length > 0 ? (
                    <div>
                      <p className="text-xs font-medium text-[var(--color-text-secondary)]">
                        Grade breakdown
                      </p>
                      <ul className="mt-1 space-y-0.5">
                        {noteBreakdown.scoreLines.map((line, index) => (
                          <li
                            key={`${line}-${index}`}
                            className="font-mono-tabular text-xs text-[var(--color-text-muted)]"
                          >
                            {line}
                          </li>
                        ))}
                      </ul>
                    </div>
                  ) : null}
                  {noteBreakdown.criticismLines.length > 0 ? (
                    <div>
                      <p className="text-xs font-medium text-[var(--color-text-secondary)]">
                        Criticisms
                      </p>
                      <ul className="mt-1 space-y-0.5">
                        {noteBreakdown.criticismLines.map((line, index) => (
                          <li
                            key={`criticism-${line}-${index}`}
                            className="text-xs text-[var(--color-text-muted)]"
                          >
                            {line}
                          </li>
                        ))}
                      </ul>
                    </div>
                  ) : null}
                </div>
              ) : null}

              {studyNoteQuery.isLoading ? (
                <SkeletonBlock className="mt-4 h-64 w-full" />
              ) : (
                <form onSubmit={handleSaveNote} className="mt-4 space-y-4">
                  <Input
                    label="Title"
                    value={noteTitle}
                    onChange={(e) => setNoteTitle(e.target.value)}
                    required
                  />

                  <div>
                    <label
                      htmlFor="note-content"
                      className="mb-1.5 block text-xs font-medium text-[var(--color-text-secondary)]"
                    >
                      Core explanation
                    </label>
                    <textarea
                      id="note-content"
                      rows={5}
                      value={noteContent}
                      onChange={(e) => setNoteContent(e.target.value)}
                      required
                      placeholder="Concise, exam-focused breakdown of this topic..."
                      className="w-full rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] p-3 text-sm text-[var(--color-text-primary)]"
                    />
                  </div>

                  <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                    <div>
                      <label
                        htmlFor="note-concepts"
                        className="mb-1.5 block text-xs font-medium text-[var(--color-text-secondary)]"
                      >
                        Key concepts (optional)
                      </label>
                      <textarea
                        id="note-concepts"
                        rows={3}
                        value={keyConcepts}
                        onChange={(e) => setKeyConcepts(e.target.value)}
                        className="w-full rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] p-2.5 text-sm text-[var(--color-text-primary)]"
                      />
                    </div>

                    <div>
                      <label
                        htmlFor="note-formulas"
                        className="mb-1.5 block text-xs font-medium text-[var(--color-text-secondary)]"
                      >
                        Key formulas (optional)
                      </label>
                      <textarea
                        id="note-formulas"
                        rows={3}
                        value={keyFormulas}
                        onChange={(e) => setKeyFormulas(e.target.value)}
                        className="font-mono-tabular w-full rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] p-2.5 text-xs text-[var(--color-text-primary)]"
                      />
                    </div>
                  </div>

                  <div>
                    <label
                      htmlFor="note-example"
                      className="mb-1.5 block text-xs font-medium text-[var(--color-text-secondary)]"
                    >
                      Worked example (optional)
                    </label>
                    <textarea
                      id="note-example"
                      rows={3}
                      value={workedExample}
                      onChange={(e) => setWorkedExample(e.target.value)}
                      className="w-full rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] p-2.5 text-sm text-[var(--color-text-primary)]"
                    />
                  </div>

                  <Input
                    label="Video URL (optional)"
                    type="url"
                    placeholder="https://..."
                    value={videoUrl}
                    onChange={(e) => setVideoUrl(e.target.value)}
                  />

                  <div className="flex justify-end">
                    <Button type="submit" disabled={saveNoteMutation.isPending}>
                      {saveNoteMutation.isPending ? (
                        <>
                          <SpinnerGap size={16} className="animate-spin" />
                          <span>Saving note...</span>
                        </>
                      ) : (
                        <span>Save study note</span>
                      )}
                    </Button>
                  </div>
                </form>
              )}
            </section>
          </div>
        </>
      )}
    </PageReveal>
  );
}
