"use client";

import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  BookOpenText,
  CheckCircle,
  GitBranch,
  Plus,
  SpinnerGap,
  Trash,
  WarningCircle,
} from "@phosphor-icons/react";
import { adminApi } from "@/lib/api/admin";
import { prerequisitesApi, studyNotesApi } from "@/lib/api/learning";
import { syllabusApi } from "@/lib/api/syllabus";
import { ApiError } from "@/lib/api/client";
import { queryKeys } from "@/lib/query-keys";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { PageReveal } from "@/components/shared/motion";
import { EmptyState, ErrorState, SkeletonBlock } from "@/components/shared/states";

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

  const studyNoteQuery = useQuery({
    queryKey: queryKeys.studyNote(activeTopicId ?? 0),
    queryFn: async () => {
      try {
        return await studyNotesApi.getByTopic(activeTopicId!);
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
    },
    onError: (err) => {
      setNotice(null);
      setFormError(
        err instanceof ApiError ? err.detail : "Could not save study note."
      );
    },
  });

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
            <section className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-5 lg:col-span-7">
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
