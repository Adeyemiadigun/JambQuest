"use client";

import { useMemo, useState } from "react";
import Link from "next/link";
import { useParams, useRouter, useSearchParams } from "next/navigation";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  ArrowLeft,
  ArrowRight,
  CheckCircle,
  Clock,
  Flag,
  X,
  XCircle,
} from "@phosphor-icons/react";
import { attemptsApi } from "@/lib/api/attempts";
import { mocksApi } from "@/lib/api/learning";
import { ApiError } from "@/lib/api/client";
import { queryKeys } from "@/lib/query-keys";
import { readReviewSnapshot } from "@/stores/exam-store";
import type { ErrorCategory, QuestionResult } from "@/types/api";
import { cn, formatDurationSeconds, formatPercent } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { DoubleBezel } from "@/components/shared/surfaces";
import { FluidTabs, MasteryRing } from "@/components/shared/atelier-ui";
import { ErrorState, SkeletonBlock } from "@/components/shared/states";
import { MockSummaryPanel } from "@/components/review/mock-summary-panel";

const ERROR_TAGS: { value: ErrorCategory; label: string }[] = [
  { value: "forgot_formula", label: "Forgot formula" },
  { value: "unit_conversion_arithmetic", label: "Unit / arithmetic" },
  { value: "misread_question", label: "Misread question" },
  { value: "did_not_understand_concept", label: "Concept gap" },
];

const REPORT_REASONS = [
  "Wrong answer key",
  "Typo or unclear stem",
  "Broken or missing diagram",
  "Wrong topic classification",
] as const;

export default function ExamReviewPage() {
  const params = useParams<{ attemptId: string }>();
  const searchParams = useSearchParams();
  const router = useRouter();
  const queryClient = useQueryClient();

  const attemptId = Number(params.attemptId);
  const isMockHint = searchParams.get("type") === "mock";

  const cachedSnapshot = useMemo(
    () => (Number.isFinite(attemptId) ? readReviewSnapshot(attemptId) : null),
    [attemptId]
  );

  const detailQuery = useQuery({
    queryKey: queryKeys.attemptDetail(attemptId),
    queryFn: () => attemptsApi.getDetail(attemptId),
    enabled: Number.isFinite(attemptId) && !cachedSnapshot,
  });

  const mockSummaryQuery = useQuery({
    queryKey: queryKeys.mockSummary(attemptId),
    queryFn: () => mocksApi.getSummary(attemptId),
    enabled:
      Number.isFinite(attemptId) &&
      !cachedSnapshot?.submitResponse.mockSummary &&
      isMockHint,
  });

  const [filter, setFilter] = useState<"all" | "incorrect" | "correct" | "slow">(
    "all"
  );
  const [taggedErrors, setTaggedErrors] = useState<Record<number, ErrorCategory>>({});
  const [reportTargetId, setReportTargetId] = useState<number | null>(null);
  const [reportReason, setReportReason] = useState<string>(REPORT_REASONS[0]);
  const [reportDescription, setReportDescription] = useState("");
  const [reportedIds, setReportedIds] = useState<number[]>([]);

  const tagMutation = useMutation({
    mutationFn: ({
      questionId,
      category,
    }: {
      questionId: number;
      category: ErrorCategory;
    }) => attemptsApi.tagAnswerError(attemptId, questionId, category),
    onSuccess: (res) => {
      setTaggedErrors((prev) => ({ ...prev, [res.questionId]: res.category }));
      queryClient.invalidateQueries({ queryKey: ["dashboard"] });
      queryClient.invalidateQueries({ queryKey: queryKeys.errorTaxonomy });
    },
  });

  const reportMutation = useMutation({
    mutationFn: () =>
      attemptsApi.reportQuestion(reportTargetId!, {
        reason: reportReason,
        description: reportDescription.trim() || null,
      }),
    onSuccess: () => {
      if (reportTargetId !== null) {
        setReportedIds((prev) => [...prev, reportTargetId]);
      }
      setReportTargetId(null);
      setReportDescription("");
    },
  });

  const smartRetakeMutation = useMutation({
    mutationFn: () =>
      attemptsApi.createSmartRetake({
        sourceAttemptId: attemptId,
        subjectId: cachedSnapshot?.meta.subjectId ?? 1,
        topicId: cachedSnapshot?.meta.topicId ?? null,
        questionCount: 10,
        timeLimitMinutes: 20,
      }),
    onSuccess: (res) => {
      if (typeof window !== "undefined") {
        window.sessionStorage.setItem(
          `jamquest:attempt-meta:${res.attemptId}`,
          JSON.stringify({
            mode: "smart_retake",
            subjectId: cachedSnapshot?.meta.subjectId ?? null,
            subjectName: cachedSnapshot?.meta.subjectName
              ? `${cachedSnapshot.meta.subjectName} · Smart Retake`
              : "Smart Retake",
            topicId: cachedSnapshot?.meta.topicId ?? null,
            timeLimitMinutes: res.timeLimitMinutes,
            totalQuestions: res.totalQuestions,
          })
        );
      }
      router.push(`/exam/${res.attemptId}`);
    },
  });

  if (!cachedSnapshot && detailQuery.isLoading) {
    return (
      <div className="mx-auto w-full max-w-[860px] space-y-5 px-4 py-6">
        <SkeletonBlock className="h-10 w-40" />
        <SkeletonBlock className="h-44 w-full" />
        <SkeletonBlock className="h-64 w-full" />
      </div>
    );
  }

  if (!cachedSnapshot && (detailQuery.isError || !detailQuery.data)) {
    return (
      <div className="mx-auto w-full max-w-[680px] px-4 py-10">
        <ErrorState
          message="Could not load attempt review."
          onRetry={() => detailQuery.refetch()}
        />
      </div>
    );
  }

  const submitRes = cachedSnapshot?.submitResponse ?? null;
  const detail = detailQuery.data ?? null;
  const score = submitRes?.score ?? detail?.score ?? 0;
  const totalQuestions = submitRes?.totalQuestions ?? detail?.totalQuestions ?? 0;
  const percentage = submitRes?.percentage ?? detail?.percentage ?? 0;
  const passed = submitRes?.passed ?? detail?.passed ?? false;
  const results: QuestionResult[] = submitRes?.results ?? detail?.results ?? [];
  const mockSummary = submitRes?.mockSummary ?? mockSummaryQuery.data ?? null;
  const optionsByQuestionId = cachedSnapshot?.optionsByQuestionId ?? {};

  const filteredResults = results.filter((item) => {
    if (filter === "incorrect") return !item.isCorrect;
    if (filter === "correct") return item.isCorrect;
    if (filter === "slow") return item.timeTakenSeconds >= 40;
    return true;
  });

  return (
    <div className="mx-auto flex w-full max-w-[880px] flex-col gap-6 px-4 pb-16 pt-5 sm:px-6">
      <div className="flex items-center justify-between gap-3">
        <Link
          href="/dashboard"
          className="inline-flex min-h-[40px] items-center gap-1.5 text-sm text-[var(--color-text-secondary)] hover:text-[var(--color-text-primary)]"
        >
          <ArrowLeft size={16} weight="regular" />
          Back to overview
        </Link>
        <Button asChild variant="secondary" size="sm">
          <Link href="/practice/new">New practice</Link>
        </Button>
      </div>

      {/* UTME Mock Summary Panel (if mock) */}
      {mockSummary ? <MockSummaryPanel summary={mockSummary} /> : null}

      {/* Editorial Verdict Dossier */}
      <section
        className={cn(
          "rounded-[4px] p-6 sm:p-7",
          passed
            ? "bg-gradient-to-br from-[#0F766E] to-[#0B5A54] text-white"
            : "border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] text-[var(--color-text-primary)]"
        )}
      >
        <div className="flex flex-col gap-5 sm:flex-row sm:items-center sm:justify-between">
          <div className="flex items-center gap-5">
            <MasteryRing
              value={percentage}
              size={92}
              strokeWidth={6}
              label={formatPercent(percentage)}
              sublabel={passed ? "Mastered" : "Review"}
              inverted={passed}
            />
            <div className="space-y-1">
              <p
                className={cn(
                  "font-mono-tabular text-[11px] uppercase tracking-[0.14em]",
                  passed ? "text-white/75" : "text-[var(--color-text-muted)]"
                )}
              >
                Attempt #{attemptId} verdict
              </p>
              <h1 className="font-display text-3xl font-medium sm:text-4xl">
                <span className="font-mono-tabular">
                  {score} / {totalQuestions}
                </span>
              </h1>
              <span
                className={cn(
                  "inline-flex items-center gap-1.5 font-mono-tabular text-xs font-medium",
                  passed ? "text-white/90" : "text-[var(--color-status-warn)]"
                )}
              >
                {passed ? (
                  <CheckCircle size={15} weight="regular" />
                ) : (
                  <XCircle size={15} weight="regular" />
                )}
                {passed ? "Passed 60% mastery line" : "Below 60% mastery line"}
              </span>
            </div>
          </div>

          {submitRes ? (
            <div
              className={cn(
                "flex flex-wrap gap-3 border-t pt-3 font-mono-tabular text-xs sm:border-t-0 sm:pt-0",
                passed
                  ? "border-white/15 text-white/80"
                  : "border-[var(--color-border-hairline)] text-[var(--color-text-secondary)]"
              )}
            >
              <span>+{submitRes.newMistakesCount} new mistakes</span>
              <span>· {submitRes.updatedMistakesCount} updated</span>
              <span>· {submitRes.resolvedMistakesCount} resolved</span>
            </div>
          ) : null}
        </div>
      </section>

      {/* Tier 2 On-Demand Smart Retake Callout */}
      {submitRes?.recommendSmartRetake && cachedSnapshot?.meta.subjectId ? (
        <div className="flex flex-col gap-3 rounded-[var(--radius-core)] border border-[var(--color-accent)]/30 bg-[var(--color-accent-tint)] p-4 sm:flex-row sm:items-center sm:justify-between sm:p-5">
          <div className="space-y-1">
            <h2 className="text-sm font-medium text-[var(--color-accent-ink)]">
              Smart Retake recommended
            </h2>
            <p className="max-w-[54ch] text-xs leading-relaxed text-[var(--color-text-secondary)]">
              Drill your missed questions alongside linked numerical and diagram
              siblings to build real transfer.
            </p>
          </div>
          <Button
            onClick={() => smartRetakeMutation.mutate()}
            disabled={smartRetakeMutation.isPending}
            className="w-full shrink-0 sm:w-auto"
          >
            {smartRetakeMutation.isPending
              ? "Assembling..."
              : "Launch Smart Retake"}
            <ArrowRight size={16} weight="regular" />
          </Button>
        </div>
      ) : null}

      {smartRetakeMutation.isError ? (
        <p className="text-xs text-[var(--color-status-fail)]">
          {smartRetakeMutation.error instanceof ApiError
            ? smartRetakeMutation.error.detail
            : "Could not start Smart Retake."}
        </p>
      ) : null}

      {/* Timing Diagnostics Strip */}
      {submitRes && submitRes.timingDiagnostics.length > 0 ? (
        <section className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          {submitRes.timingDiagnostics.map((item) => (
            <div
              key={item.category}
              className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-4"
            >
              <div className="flex items-center justify-between text-xs">
                <span className="font-medium text-[var(--color-text-primary)]">
                  {item.diagnosis}
                </span>
                <span className="font-mono-tabular text-[var(--color-text-muted)]">
                  {item.questionCount} Qs
                </span>
              </div>
              <p className="mt-1.5 text-xs leading-relaxed text-[var(--color-text-secondary)]">
                {item.practiceAction}
              </p>
            </div>
          ))}
        </section>
      ) : null}

      {/* Spring-Animated Question Filter Tabs */}
      <FluidTabs
        items={[
          { value: "all" as const, label: "All", count: results.length },
          {
            value: "incorrect" as const,
            label: "Incorrect",
            count: results.filter((r) => !r.isCorrect).length,
          },
          {
            value: "correct" as const,
            label: "Correct",
            count: results.filter((r) => r.isCorrect).length,
          },
          {
            value: "slow" as const,
            label: "Slow ≥ 40s",
            count: results.filter((r) => r.timeTakenSeconds >= 40).length,
          },
        ]}
        value={filter}
        onChange={setFilter}
        layoutId="review-filter-tabs"
        ariaLabel="Filter reviewed questions"
      />

      {/* Question-by-Question Review */}
      <div className="space-y-4">
        {filteredResults.map((item, idx) => {
          const opts = optionsByQuestionId[item.questionId];
          const selectedOpt = opts?.find((o) => o.id === item.selectedOptionId);
          const correctOpt = opts?.find((o) => o.id === item.correctOptionId);
          const activeTag = taggedErrors[item.questionId];
          const isReported = reportedIds.includes(item.questionId);

          return (
            <DoubleBezel
              key={item.questionId}
              innerClassName="space-y-4 p-4 sm:p-5"
            >
              <div className="flex flex-wrap items-center justify-between gap-2 text-xs">
                <div className="flex items-center gap-2">
                  <span
                    className={cn(
                      "inline-flex items-center gap-1 rounded-[var(--radius-keycap)] px-2 py-0.5 font-medium",
                      item.isCorrect
                        ? "bg-[var(--color-status-pass-bg)] text-[var(--color-status-pass)]"
                        : "bg-[var(--color-status-fail-bg)] text-[var(--color-status-fail)]"
                    )}
                  >
                    {item.isCorrect ? "Correct" : "Incorrect"}
                  </span>
                  <span className="text-[var(--color-text-secondary)]">
                    {item.topicName}
                  </span>
                </div>

                <div className="flex items-center gap-3 font-mono-tabular text-[var(--color-text-muted)]">
                  {item.timeTakenSeconds > 0 ? (
                    <span className="inline-flex items-center gap-1">
                      <Clock size={14} weight="regular" />
                      {formatDurationSeconds(item.timeTakenSeconds)}
                    </span>
                  ) : null}
                  <span>#{idx + 1}</span>
                </div>
              </div>

              <p className="text-sm leading-relaxed text-[var(--color-text-primary)] sm:text-base">
                {item.questionText}
              </p>

              <div className="grid grid-cols-1 gap-2 text-xs sm:grid-cols-2">
                <div className="rounded-[var(--radius-control)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] p-3">
                  <p className="text-[var(--color-text-muted)]">Your answer</p>
                  <p className="mt-1 font-medium text-[var(--color-text-primary)]">
                    {selectedOpt
                      ? `${selectedOpt.optionLetter}. ${selectedOpt.optionText}`
                      : item.selectedOptionId
                        ? `Option #${item.selectedOptionId}`
                        : "Unanswered"}
                  </p>
                </div>
                <div className="rounded-[var(--radius-control)] border border-[var(--color-status-pass)]/25 bg-[var(--color-status-pass-bg)] p-3">
                  <p className="text-[var(--color-status-pass)]">Correct answer</p>
                  <p className="mt-1 font-medium text-[var(--color-text-primary)]">
                    {correctOpt
                      ? `${correctOpt.optionLetter}. ${correctOpt.optionText}`
                      : `Option #${item.correctOptionId}`}
                  </p>
                </div>
              </div>

              {item.explanation ? (
                <div className="rounded-[var(--radius-control)] bg-[var(--color-surface-canvas)] p-3.5 text-xs leading-relaxed text-[var(--color-text-secondary)] sm:text-sm">
                  <span className="font-medium text-[var(--color-text-primary)]">
                    Explanation:{" "}
                  </span>
                  {item.explanation}
                </div>
              ) : null}

              {/* Error Taxonomy Tagger (missed answers only) */}
              {!item.isCorrect ? (
                <div className="space-y-2 border-t border-[var(--color-border-hairline)] pt-3">
                  <p className="text-xs text-[var(--color-text-muted)]">
                    Why did you miss this? (Tags unlock your #1 mark-loser report)
                  </p>
                  <div className="flex flex-wrap gap-2">
                    {ERROR_TAGS.map((tag) => {
                      const selected = activeTag === tag.value;
                      return (
                        <button
                          key={tag.value}
                          type="button"
                          onClick={() =>
                            tagMutation.mutate({
                              questionId: item.questionId,
                              category: tag.value,
                            })
                          }
                          className={cn(
                            "min-h-[36px] rounded-[var(--radius-keycap)] border px-2.5 text-xs font-medium transition-colors duration-150",
                            selected
                              ? "border-[var(--color-accent)] bg-[var(--color-accent-tint)] text-[var(--color-accent-ink)]"
                              : "border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] text-[var(--color-text-secondary)]"
                          )}
                        >
                          {tag.label}
                        </button>
                      );
                    })}
                  </div>
                </div>
              ) : null}

              <div className="flex items-center justify-between pt-1 text-xs">
                <span className="text-[var(--color-text-muted)]">
                  {item.practiceAction ?? ""}
                </span>
                <button
                  type="button"
                  disabled={isReported}
                  onClick={() => setReportTargetId(item.questionId)}
                  className="inline-flex min-h-[36px] items-center gap-1 text-[var(--color-text-muted)] hover:text-[var(--color-text-primary)] disabled:opacity-50"
                >
                  <Flag size={14} weight="regular" />
                  {isReported ? "Reported" : "Report issue"}
                </button>
              </div>
            </DoubleBezel>
          );
        })}
      </div>

      {/* Report Question Modal */}
      {reportTargetId !== null ? (
        <div className="fixed inset-0 z-50 flex items-end justify-center sm:items-center sm:p-4">
          <div
            aria-hidden="true"
            onClick={() => setReportTargetId(null)}
            className="fixed inset-0 bg-[var(--color-text-primary)]/40"
          />
          <div
            role="dialog"
            aria-modal="true"
            aria-label="Report question"
            className="relative z-10 w-full rounded-t-[var(--radius-shell)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-5 pb-[calc(1.25rem+env(safe-area-inset-bottom))] shadow-[var(--shadow-floating)] sm:max-w-[440px] sm:rounded-[var(--radius-shell)] sm:pb-5"
          >
            <div className="mb-4 flex items-center justify-between">
              <h2 className="font-display text-2xl font-medium text-[var(--color-text-primary)]">
                Report question
              </h2>
              <button
                type="button"
                aria-label="Close report dialog"
                onClick={() => setReportTargetId(null)}
                className="inline-flex h-9 w-9 items-center justify-center rounded-[var(--radius-control)] text-[var(--color-text-secondary)]"
              >
                <X size={18} weight="regular" />
              </button>
            </div>

            <div className="space-y-4">
              <div className="flex flex-col gap-2">
                <label
                  htmlFor="report-reason"
                  className="text-sm font-medium text-[var(--color-text-primary)]"
                >
                  Reason
                </label>
                <select
                  id="report-reason"
                  value={reportReason}
                  onChange={(e) => setReportReason(e.target.value)}
                  className="min-h-[44px] rounded-[var(--radius-control)] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] px-3 text-base text-[var(--color-text-primary)]"
                >
                  {REPORT_REASONS.map((reason) => (
                    <option key={reason} value={reason}>
                      {reason}
                    </option>
                  ))}
                </select>
              </div>

              <div className="flex flex-col gap-2">
                <label
                  htmlFor="report-desc"
                  className="text-sm font-medium text-[var(--color-text-primary)]"
                >
                  Details (optional)
                </label>
                <textarea
                  id="report-desc"
                  rows={3}
                  value={reportDescription}
                  onChange={(e) => setReportDescription(e.target.value)}
                  className="rounded-[var(--radius-control)] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] p-3 text-base text-[var(--color-text-primary)]"
                />
              </div>

              <Button
                className="w-full"
                disabled={reportMutation.isPending}
                onClick={() => reportMutation.mutate()}
              >
                {reportMutation.isPending ? "Sending..." : "Submit report"}
              </Button>
            </div>
          </div>
        </div>
      ) : null}
    </div>
  );
}
