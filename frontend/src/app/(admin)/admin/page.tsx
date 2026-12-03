"use client";

import { useState } from "react";
import Link from "next/link";
import { useMutation, useQuery } from "@tanstack/react-query";
import {
  ArrowRight,
  ChartLineUp,
  CheckCircle,
  Cpu,
  FileArrowUp,
  Flag,
  GitBranch,
  ImageSquare,
  SpinnerGap,
  WarningCircle,
} from "@phosphor-icons/react";
import { adminApi } from "@/lib/api/admin";
import { syllabusApi } from "@/lib/api/syllabus";
import { ApiError } from "@/lib/api/client";
import { queryKeys } from "@/lib/query-keys";
import type { QuestionModelJobStatus } from "@/types/api";
import { Button } from "@/components/ui/button";
import { PageReveal, SectionReveal } from "@/components/shared/motion";
import { ErrorState, SkeletonBlock } from "@/components/shared/states";

function formatUtcTime(iso: string | null): string {
  if (!iso) return "—";
  return new Date(iso).toLocaleString("en-GB", {
    day: "2-digit",
    month: "short",
    hour: "2-digit",
    minute: "2-digit",
    second: "2-digit",
    timeZone: "UTC",
  }) + " UTC";
}

export default function AdminOverviewPage() {
  const [selectedSubjectId, setSelectedSubjectId] = useState<number | "">("");
  const [threshold, setThreshold] = useState("0.82");
  const [activeJobId, setActiveJobId] = useState<string | null>(null);
  const [trendNotice, setTrendNotice] = useState<{
    subjectName: string;
    computed: number;
  } | null>(null);
  const [jobError, setJobError] = useState<string | null>(null);

  const syllabusQuery = useQuery({
    queryKey: queryKeys.syllabus,
    queryFn: () => syllabusApi.getSyllabus(),
    staleTime: 60_000,
  });

  const openReportsQuery = useQuery({
    queryKey: queryKeys.adminReports(1, 1),
    queryFn: () => adminApi.getOpenReports(1, 1),
    staleTime: 30_000,
  });

  const jobStatusQuery = useQuery({
    queryKey: queryKeys.adminJobStatus(activeJobId ?? "none"),
    queryFn: () => adminApi.getJobStatus(activeJobId!),
    enabled: Boolean(activeJobId),
    refetchInterval: (query) => {
      const status = query.state.data?.status;
      if (status === "completed" || status === "failed" || status === "cancelled") {
        return false;
      }
      return 2000;
    },
  });

  const computeTrendsMutation = useMutation({
    mutationFn: ({ subjectId }: { subjectId: number; subjectName: string }) =>
      adminApi.computeTrends(subjectId),
    onSuccess: (data, variables) => {
      setJobError(null);
      setTrendNotice({
        subjectName: variables.subjectName,
        computed: data.computed,
      });
    },
    onError: (err) => {
      setJobError(
        err instanceof ApiError ? err.detail : "Failed to compute topic trends."
      );
    },
  });

  const enqueueModelsMutation = useMutation({
    mutationFn: ({
      subjectId,
      similarityThreshold,
    }: {
      subjectId: number;
      similarityThreshold: number;
    }) => adminApi.enqueueQuestionModels(subjectId, similarityThreshold),
    onSuccess: (job: QuestionModelJobStatus) => {
      setJobError(null);
      setActiveJobId(job.jobId);
    },
    onError: (err) => {
      setJobError(
        err instanceof ApiError
          ? err.detail
          : "Failed to enqueue question model job."
      );
    },
  });

  const subjects = syllabusQuery.data ?? [];
  const totalTopics = subjects.reduce((sum, s) => sum + s.topics.length, 0);
  const totalQuestions = subjects.reduce((sum, s) => sum + s.questionCount, 0);
  const openReports = openReportsQuery.data?.totalCount ?? 0;

  const effectiveSubjectId =
    selectedSubjectId === "" ? (subjects[0]?.id ?? "") : selectedSubjectId;

  function handleEnqueueModels(e: React.FormEvent) {
    e.preventDefault();
    if (!effectiveSubjectId) return;
    const parsedThreshold = Number.parseFloat(threshold);
    if (Number.isNaN(parsedThreshold) || parsedThreshold < 0.5 || parsedThreshold > 0.99) {
      setJobError("Similarity threshold must be between 0.50 and 0.99.");
      return;
    }
    enqueueModelsMutation.mutate({
      subjectId: Number(effectiveSubjectId),
      similarityThreshold: parsedThreshold,
    });
  }

  return (
    <PageReveal className="space-y-8">
      {/* Editorial Header */}
      <header className="flex flex-col gap-3 border-b border-[var(--color-border-hairline)] pb-6 sm:flex-row sm:items-end sm:justify-between">
        <div>
          <p className="font-mono-tabular text-xs uppercase tracking-wider text-[var(--color-accent-ink)]">
            Admin operations
          </p>
          <h1 className="font-display mt-1 text-3xl font-medium tracking-tight text-[var(--color-text-primary)] sm:text-4xl">
            Platform control room
          </h1>
          <p className="mt-1.5 max-w-2xl text-sm text-[var(--color-text-secondary)]">
            Monitor syllabus inventory, trigger analytics compute pipelines, and
            jump straight into question imports, diagrams, prerequisites, or
            student reports.
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          <Button asChild size="sm">
            <Link href="/admin/question-bank">
              <FileArrowUp size={16} weight="regular" />
              <span>Import question bank</span>
            </Link>
          </Button>
          <Button asChild variant="secondary" size="sm">
            <Link href="/admin/reports">
              <Flag size={16} weight="regular" />
              <span>Triage reports</span>
            </Link>
          </Button>
        </div>
      </header>

      {/* KPI Strip */}
      {syllabusQuery.isLoading ? (
        <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
          <SkeletonBlock className="h-24 w-full" />
          <SkeletonBlock className="h-24 w-full" />
          <SkeletonBlock className="h-24 w-full" />
          <SkeletonBlock className="h-24 w-full" />
        </div>
      ) : syllabusQuery.isError ? (
        <ErrorState
          title="Could not load syllabus inventory"
          message="Check that your API server is running and your admin session is active."
          onRetry={() => syllabusQuery.refetch()}
        />
      ) : (
        <SectionReveal className="grid grid-cols-2 gap-3 lg:grid-cols-4">
          <div className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-4">
            <p className="text-xs text-[var(--color-text-muted)]">Subjects</p>
            <p className="font-mono-tabular mt-2 text-2xl font-medium text-[var(--color-text-primary)]">
              {subjects.length}
            </p>
            <p className="mt-1 text-xs text-[var(--color-text-secondary)]">
              Active UTME tracks
            </p>
          </div>
          <div className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-4">
            <p className="text-xs text-[var(--color-text-muted)]">Syllabus topics</p>
            <p className="font-mono-tabular mt-2 text-2xl font-medium text-[var(--color-text-primary)]">
              {totalTopics}
            </p>
            <p className="mt-1 text-xs text-[var(--color-text-secondary)]">
              Tagged across all subjects
            </p>
          </div>
          <div className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-4">
            <p className="text-xs text-[var(--color-text-muted)]">Question bank</p>
            <p className="font-mono-tabular mt-2 text-2xl font-medium text-[var(--color-text-primary)]">
              {totalQuestions.toLocaleString()}
            </p>
            <p className="mt-1 text-xs text-[var(--color-text-secondary)]">
              Owned in PostgreSQL
            </p>
          </div>
          <Link
            href="/admin/reports"
            className="group rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-4 transition-colors hover:border-[var(--color-accent)]/40"
          >
            <div className="flex items-center justify-between">
              <p className="text-xs text-[var(--color-text-muted)]">Open reports</p>
              <ArrowRight
                size={14}
                weight="regular"
                className="text-[var(--color-text-muted)] transition-transform group-hover:translate-x-0.5 group-hover:text-[var(--color-accent-ink)]"
              />
            </div>
            <p
              className={`font-mono-tabular mt-2 text-2xl font-medium ${
                openReports > 0
                  ? "text-[var(--color-status-warn)]"
                  : "text-[var(--color-status-pass)]"
              }`}
            >
              {openReports}
            </p>
            <p className="mt-1 text-xs text-[var(--color-text-secondary)]">
              {openReports > 0 ? "Awaiting review" : "Queue clear"}
            </p>
          </Link>
        </SectionReveal>
      )}

      {/* Quick Workflows */}
      <SectionReveal className="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-4">
        {[
          {
            href: "/admin/question-bank",
            title: "Import Question Bank",
            desc: "Upload .json chapter bundles or paste JSON payloads directly.",
            icon: FileArrowUp,
          },
          {
            href: "/admin/questions",
            title: "Questions & Diagrams",
            desc: "Lookup by exam reference and attach or detach Cloudinary diagrams.",
            icon: ImageSquare,
          },
          {
            href: "/admin/syllabus",
            title: "Prerequisites & Notes",
            desc: "Maintain topic prerequisite edges and write topic study notes.",
            icon: GitBranch,
          },
          {
            href: "/admin/reports",
            title: "Student Reports",
            desc: "Review or dismiss flagged questions from practice and mock sessions.",
            icon: Flag,
          },
        ].map((item) => {
          const Icon = item.icon;
          return (
            <Link
              key={item.href}
              href={item.href}
              className="group flex flex-col justify-between rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-4 transition-colors hover:border-[var(--color-accent)]/40"
            >
              <div>
                <div className="flex items-center justify-between">
                  <Icon
                    size={18}
                    weight="regular"
                    className="text-[var(--color-accent-ink)]"
                  />
                  <ArrowRight
                    size={15}
                    weight="regular"
                    className="text-[var(--color-text-muted)] transition-transform group-hover:translate-x-0.5 group-hover:text-[var(--color-accent-ink)]"
                  />
                </div>
                <h2 className="mt-3 text-sm font-medium text-[var(--color-text-primary)]">
                  {item.title}
                </h2>
                <p className="mt-1 text-xs leading-relaxed text-[var(--color-text-secondary)]">
                  {item.desc}
                </p>
              </div>
            </Link>
          );
        })}
      </SectionReveal>

      {/* Feedback banners */}
      {trendNotice ? (
        <div
          role="status"
          className="flex items-center justify-between gap-3 rounded-[var(--radius-control)] border border-[var(--color-status-pass)]/25 bg-[var(--color-status-pass-bg)] px-4 py-3 text-sm text-[var(--color-status-pass)]"
        >
          <span className="inline-flex items-center gap-2">
            <CheckCircle size={18} weight="regular" />
            <span>
              Computed{" "}
              <strong className="font-mono-tabular">
                {trendNotice.computed}
              </strong>{" "}
              topic trend records for {trendNotice.subjectName}.
            </span>
          </span>
          <button
            type="button"
            onClick={() => setTrendNotice(null)}
            className="text-xs underline"
          >
            Dismiss
          </button>
        </div>
      ) : null}

      {jobError ? (
        <div
          role="alert"
          className="flex items-center gap-2 rounded-[var(--radius-control)] border border-[var(--color-status-fail)]/25 bg-[var(--color-status-fail-bg)] px-4 py-3 text-sm text-[var(--color-status-fail)]"
        >
          <WarningCircle size={18} weight="regular" className="shrink-0" />
          <span>{jobError}</span>
        </div>
      ) : null}

      {/* Compute Pipelines: Trends + Semantic Question Models */}
      <SectionReveal className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        {/* Subject Ledger & Trend Compute */}
        <div className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-5 lg:col-span-7">
          <div className="flex items-center justify-between border-b border-[var(--color-border-hairline)] pb-3">
            <div>
              <h2 className="text-base font-medium text-[var(--color-text-primary)]">
                Subject inventory & topic trends
              </h2>
              <p className="mt-0.5 text-xs text-[var(--color-text-secondary)]">
                Recompute yearly recurrence rates and hot/overdue topic metrics
                after importing new questions.
              </p>
            </div>
            <ChartLineUp
              size={20}
              weight="regular"
              className="shrink-0 text-[var(--color-accent-ink)]"
            />
          </div>

          {subjects.length === 0 ? (
            <p className="py-8 text-center text-sm text-[var(--color-text-muted)]">
              No subjects found yet. Import a question bank JSON file to seed
              subjects and topics.
            </p>
          ) : (
            <div className="divide-y divide-[var(--color-border-hairline)]">
              {subjects.map((subject) => {
                const isRunning =
                  computeTrendsMutation.isPending &&
                  computeTrendsMutation.variables?.subjectId === subject.id;
                return (
                  <div
                    key={subject.id}
                    className="flex flex-col gap-3 py-3.5 sm:flex-row sm:items-center sm:justify-between"
                  >
                    <div>
                      <div className="flex items-center gap-2">
                        <span className="font-mono-tabular rounded-[3px] bg-[var(--color-surface-subtle)] px-1.5 py-0.5 text-[11px] font-medium text-[var(--color-text-secondary)]">
                          {subject.code}
                        </span>
                        <span className="text-sm font-medium text-[var(--color-text-primary)]">
                          {subject.name}
                        </span>
                      </div>
                      <p className="font-mono-tabular mt-1 text-xs text-[var(--color-text-muted)]">
                        {subject.topics.length} topics ·{" "}
                        {subject.questionCount.toLocaleString()} questions
                      </p>
                    </div>
                    <Button
                      variant="secondary"
                      size="sm"
                      disabled={computeTrendsMutation.isPending}
                      onClick={() =>
                        computeTrendsMutation.mutate({
                          subjectId: subject.id,
                          subjectName: subject.name,
                        })
                      }
                    >
                      {isRunning ? (
                        <>
                          <SpinnerGap size={15} className="animate-spin" />
                          <span>Computing...</span>
                        </>
                      ) : (
                        <span>Compute trends</span>
                      )}
                    </Button>
                  </div>
                );
              })}
            </div>
          )}
        </div>

        {/* Semantic Question Model Job Queue */}
        <div className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-5 lg:col-span-5">
          <div className="flex items-center justify-between border-b border-[var(--color-border-hairline)] pb-3">
            <div>
              <h2 className="text-base font-medium text-[var(--color-text-primary)]">
                Question model clustering
              </h2>
              <p className="mt-0.5 text-xs text-[var(--color-text-secondary)]">
                Enqueue background embedding clustering to link sibling
                questions for Smart Retakes.
              </p>
            </div>
            <Cpu
              size={20}
              weight="regular"
              className="shrink-0 text-[var(--color-accent-ink)]"
            />
          </div>

          <form onSubmit={handleEnqueueModels} className="mt-4 space-y-4">
            <div>
              <label
                htmlFor="model-subject"
                className="mb-1.5 block text-xs font-medium text-[var(--color-text-secondary)]"
              >
                Subject
              </label>
              <select
                id="model-subject"
                value={effectiveSubjectId}
                onChange={(e) => setSelectedSubjectId(Number(e.target.value))}
                disabled={subjects.length === 0}
                className="h-10 w-full rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] px-3 text-sm text-[var(--color-text-primary)]"
              >
                {subjects.map((s) => (
                  <option key={s.id} value={s.id}>
                    {s.name} ({s.questionCount} Qs)
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label
                htmlFor="similarity-threshold"
                className="mb-1.5 flex items-center justify-between text-xs font-medium text-[var(--color-text-secondary)]"
              >
                <span>Similarity threshold</span>
                <span className="font-mono-tabular text-[var(--color-text-muted)]">
                  Default 0.82
                </span>
              </label>
              <input
                id="similarity-threshold"
                type="number"
                step="0.01"
                min="0.5"
                max="0.99"
                value={threshold}
                onChange={(e) => setThreshold(e.target.value)}
                className="font-mono-tabular h-10 w-full rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] px-3 text-sm text-[var(--color-text-primary)]"
              />
            </div>

            <Button
              type="submit"
              className="w-full"
              disabled={subjects.length === 0 || enqueueModelsMutation.isPending}
            >
              {enqueueModelsMutation.isPending ? (
                <>
                  <SpinnerGap size={16} className="animate-spin" />
                  <span>Enqueueing job...</span>
                </>
              ) : (
                <span>Enqueue question model job</span>
              )}
            </Button>
          </form>

          {/* Live Job Status Card */}
          {activeJobId ? (
            <div className="mt-5 rounded-[var(--radius-control)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] p-3.5 text-xs">
              <div className="flex items-center justify-between gap-2">
                <span className="font-medium text-[var(--color-text-primary)]">
                  Background job status
                </span>
                <span
                  className={`font-mono-tabular rounded-[3px] px-2 py-0.5 font-medium ${
                    jobStatusQuery.data?.status === "completed"
                      ? "bg-[var(--color-status-pass-bg)] text-[var(--color-status-pass)]"
                      : jobStatusQuery.data?.status === "failed" ||
                          jobStatusQuery.data?.status === "cancelled"
                        ? "bg-[var(--color-status-fail-bg)] text-[var(--color-status-fail)]"
                        : "bg-[var(--color-accent-tint)] text-[var(--color-accent-ink)]"
                  }`}
                >
                  {jobStatusQuery.data?.status ?? "Polling..."}
                </span>
              </div>
              <dl className="mt-2.5 space-y-1 text-[var(--color-text-secondary)]">
                <div className="flex justify-between gap-2">
                  <dt className="text-[var(--color-text-muted)]">Job ID</dt>
                  <dd className="font-mono-tabular truncate">{activeJobId}</dd>
                </div>
                {jobStatusQuery.data?.computedModels != null ? (
                  <div className="flex justify-between gap-2">
                    <dt className="text-[var(--color-text-muted)]">
                      Computed models
                    </dt>
                    <dd className="font-mono-tabular font-medium text-[var(--color-text-primary)]">
                      {jobStatusQuery.data.computedModels}
                    </dd>
                  </div>
                ) : null}
                <div className="flex justify-between gap-2">
                  <dt className="text-[var(--color-text-muted)]">Enqueued</dt>
                  <dd className="font-mono-tabular">
                    {formatUtcTime(jobStatusQuery.data?.enqueuedAtUtc ?? null)}
                  </dd>
                </div>
                {jobStatusQuery.data?.completedAtUtc ? (
                  <div className="flex justify-between gap-2">
                    <dt className="text-[var(--color-text-muted)]">Completed</dt>
                    <dd className="font-mono-tabular">
                      {formatUtcTime(jobStatusQuery.data.completedAtUtc)}
                    </dd>
                  </div>
                ) : null}
              </dl>
              {jobStatusQuery.data?.error ? (
                <p className="mt-2 rounded-[3px] bg-[var(--color-status-fail-bg)] p-2 text-[var(--color-status-fail)]">
                  {jobStatusQuery.data.error}
                </p>
              ) : null}
            </div>
          ) : null}
        </div>
      </SectionReveal>
    </PageReveal>
  );
}
