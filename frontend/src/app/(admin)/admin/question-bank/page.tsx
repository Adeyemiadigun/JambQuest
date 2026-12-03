"use client";

import { useRef, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import {
  CheckCircle,
  Code,
  FileArrowUp,
  SpinnerGap,
  UploadSimple,
  WarningCircle,
} from "@phosphor-icons/react";
import { adminApi } from "@/lib/api/admin";
import { ApiError } from "@/lib/api/client";
import { queryKeys } from "@/lib/query-keys";
import type { QuestionBankImportDto } from "@/types/api";
import { Button } from "@/components/ui/button";
import { PageReveal } from "@/components/shared/motion";

const SAMPLE_BANK_JSON: QuestionBankImportDto = {
  book: "Physics",
  author: "JamQuest Editorial",
  part: 1,
  part_title: "Mechanics",
  chapters: [
    {
      chapter: 1,
      title: "Vectors & Scalars",
      questions: [
        {
          question_number: 1,
          exam_reference: "JAMB 2021 Q4",
          question: "Which of the following physical quantities is a vector?",
          has_diagram: false,
          options: {
            A: "Mass",
            B: "Speed",
            C: "Displacement",
            D: "Temperature",
          },
          correct_answer: "C",
          explanation:
            "Displacement has both magnitude and direction, making it a vector quantity.",
          diagram_description: null,
        },
      ],
    },
  ],
};

interface ParsedPreview {
  book: string;
  author: string;
  part: number;
  partTitle: string;
  chapterCount: number;
  questionCount: number;
}

function summarizeBank(raw: unknown): ParsedPreview | null {
  if (!raw || typeof raw !== "object") return null;
  const data = raw as Partial<QuestionBankImportDto>;
  if (!data.book || !Array.isArray(data.chapters)) return null;
  const chapterQuestions = data.chapters.reduce(
    (sum, ch) => sum + (Array.isArray(ch.questions) ? ch.questions.length : 0),
    0
  );
  const bonusQuestions = Array.isArray(data.bonus_section?.questions)
    ? data.bonus_section.questions.length
    : 0;
  return {
    book: String(data.book),
    author: String(data.author ?? "Unknown"),
    part: Number(data.part ?? 1),
    partTitle: String(data.part_title ?? "General"),
    chapterCount: data.chapters.length + (data.bonus_section ? 1 : 0),
    questionCount: chapterQuestions + bonusQuestions,
  };
}

export default function AdminQuestionBankPage() {
  const queryClient = useQueryClient();
  const fileInputRef = useRef<HTMLInputElement>(null);

  const [mode, setMode] = useState<"file" | "json">("file");
  const [selectedFile, setSelectedFile] = useState<File | null>(null);
  const [filePreview, setFilePreview] = useState<ParsedPreview | null>(null);
  const [rawJson, setRawJson] = useState("");
  const [parseError, setParseError] = useState<string | null>(null);
  const [successCount, setSuccessCount] = useState<number | null>(null);
  const [serverError, setServerError] = useState<string | null>(null);

  const uploadFileMutation = useMutation({
    mutationFn: (file: File) => adminApi.uploadQuestionBankFile(file),
    onSuccess: (res) => {
      setServerError(null);
      setSuccessCount(res.imported);
      setSelectedFile(null);
      setFilePreview(null);
      if (fileInputRef.current) fileInputRef.current.value = "";
      queryClient.invalidateQueries({ queryKey: queryKeys.syllabus });
    },
    onError: (err) => {
      setSuccessCount(null);
      setServerError(
        err instanceof ApiError ? err.detail : "Question bank upload failed."
      );
    },
  });

  const importJsonMutation = useMutation({
    mutationFn: (payload: QuestionBankImportDto) =>
      adminApi.importQuestionBankJson(payload),
    onSuccess: (res) => {
      setServerError(null);
      setSuccessCount(res.imported);
      queryClient.invalidateQueries({ queryKey: queryKeys.syllabus });
    },
    onError: (err) => {
      setSuccessCount(null);
      setServerError(
        err instanceof ApiError ? err.detail : "Question bank import failed."
      );
    },
  });

  async function handleFileChange(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0] ?? null;
    setParseError(null);
    setServerError(null);
    setSuccessCount(null);
    setSelectedFile(file);
    setFilePreview(null);

    if (!file) return;

    if (!file.name.toLowerCase().endsWith(".json")) {
      setParseError("Only .json files are accepted.");
      return;
    }
    if (file.size > 10 * 1024 * 1024) {
      setParseError("File exceeds the 10 MB upload limit.");
      return;
    }

    try {
      const text = await file.text();
      const parsed = JSON.parse(text) as unknown;
      const summary = summarizeBank(parsed);
      if (!summary) {
        setParseError(
          "JSON is missing required fields (`book` and `chapters[]`)."
        );
        return;
      }
      setFilePreview(summary);
    } catch {
      setParseError("Could not parse JSON file. Check for syntax errors.");
    }
  }

  function handleJsonSubmit(e: React.FormEvent) {
    e.preventDefault();
    setParseError(null);
    setServerError(null);
    setSuccessCount(null);

    try {
      const parsed = JSON.parse(rawJson) as QuestionBankImportDto;
      const summary = summarizeBank(parsed);
      if (!summary) {
        setParseError(
          "Payload must include `book`, `author`, `part`, `part_title`, and `chapters[]`."
        );
        return;
      }
      importJsonMutation.mutate(parsed);
    } catch {
      setParseError("Invalid JSON syntax. Fix formatting before importing.");
    }
  }

  const isBusy = uploadFileMutation.isPending || importJsonMutation.isPending;

  return (
    <PageReveal className="space-y-6">
      <header className="border-b border-[var(--color-border-hairline)] pb-5">
        <p className="font-mono-tabular text-xs uppercase tracking-wider text-[var(--color-accent-ink)]">
          Question bank ingestion
        </p>
        <h1 className="font-display mt-1 text-3xl font-medium tracking-tight text-[var(--color-text-primary)]">
          Import syllabus & questions
        </h1>
        <p className="mt-1.5 max-w-2xl text-sm text-[var(--color-text-secondary)]">
          Upload a topic-tagged JSON bundle (up to 10 MB) or paste a JSON
          payload. Subjects, topics, and questions are upserted directly into
          PostgreSQL.
        </p>
      </header>

      {/* Mode Switcher */}
      <div className="inline-flex rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] p-1">
        <button
          type="button"
          onClick={() => {
            setMode("file");
            setParseError(null);
            setServerError(null);
          }}
          className={`inline-flex h-8 items-center gap-2 rounded-[3px] px-3 text-xs font-medium transition-colors ${
            mode === "file"
              ? "bg-[var(--color-accent)] text-white"
              : "text-[var(--color-text-secondary)] hover:text-[var(--color-text-primary)]"
          }`}
        >
          <FileArrowUp size={15} weight="regular" />
          <span>Upload .json file</span>
        </button>
        <button
          type="button"
          onClick={() => {
            setMode("json");
            setParseError(null);
            setServerError(null);
          }}
          className={`inline-flex h-8 items-center gap-2 rounded-[3px] px-3 text-xs font-medium transition-colors ${
            mode === "json"
              ? "bg-[var(--color-accent)] text-white"
              : "text-[var(--color-text-secondary)] hover:text-[var(--color-text-primary)]"
          }`}
        >
          <Code size={15} weight="regular" />
          <span>Paste JSON payload</span>
        </button>
      </div>

      {successCount !== null ? (
        <div
          role="status"
          className="flex items-center gap-2.5 rounded-[var(--radius-control)] border border-[var(--color-status-pass)]/25 bg-[var(--color-status-pass-bg)] px-4 py-3 text-sm text-[var(--color-status-pass)]"
        >
          <CheckCircle size={18} weight="regular" className="shrink-0" />
          <span>
            Imported{" "}
            <strong className="font-mono-tabular">{successCount}</strong>{" "}
            questions into PostgreSQL. Remember to run{" "}
            <strong>Compute trends</strong> on the Overview page if you added
            new years.
          </span>
        </div>
      ) : null}

      {parseError || serverError ? (
        <div
          role="alert"
          className="flex items-center gap-2.5 rounded-[var(--radius-control)] border border-[var(--color-status-fail)]/25 bg-[var(--color-status-fail-bg)] px-4 py-3 text-sm text-[var(--color-status-fail)]"
        >
          <WarningCircle size={18} weight="regular" className="shrink-0" />
          <span>{parseError ?? serverError}</span>
        </div>
      ) : null}

      {mode === "file" ? (
        <div className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-6">
          <label
            htmlFor="bank-file-upload"
            className="flex cursor-pointer flex-col items-center justify-center rounded-[var(--radius-control)] border border-dashed border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] px-6 py-10 text-center transition-colors hover:border-[var(--color-accent)]"
          >
            <UploadSimple
              size={28}
              weight="regular"
              className="text-[var(--color-accent-ink)]"
            />
            <span className="mt-3 text-sm font-medium text-[var(--color-text-primary)]">
              {selectedFile
                ? selectedFile.name
                : "Select a .json question bank file"}
            </span>
            <span className="mt-1 text-xs text-[var(--color-text-muted)]">
              Maximum 10 MB · snake_case chapter/question schema
            </span>
            <input
              ref={fileInputRef}
              id="bank-file-upload"
              type="file"
              accept=".json,application/json"
              onChange={handleFileChange}
              className="sr-only"
            />
          </label>

          {filePreview ? (
            <div className="mt-5 rounded-[var(--radius-control)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] p-4">
              <p className="font-mono-tabular text-xs uppercase tracking-wider text-[var(--color-text-muted)]">
                Pre-upload inspection
              </p>
              <dl className="mt-3 grid grid-cols-2 gap-3 text-sm sm:grid-cols-4">
                <div>
                  <dt className="text-xs text-[var(--color-text-muted)]">
                    Subject / Book
                  </dt>
                  <dd className="mt-0.5 font-medium text-[var(--color-text-primary)]">
                    {filePreview.book}
                  </dd>
                </div>
                <div>
                  <dt className="text-xs text-[var(--color-text-muted)]">Part</dt>
                  <dd className="mt-0.5 font-medium text-[var(--color-text-primary)]">
                    Part {filePreview.part} · {filePreview.partTitle}
                  </dd>
                </div>
                <div>
                  <dt className="text-xs text-[var(--color-text-muted)]">
                    Chapters / Topics
                  </dt>
                  <dd className="font-mono-tabular mt-0.5 font-medium text-[var(--color-text-primary)]">
                    {filePreview.chapterCount}
                  </dd>
                </div>
                <div>
                  <dt className="text-xs text-[var(--color-text-muted)]">
                    Questions detected
                  </dt>
                  <dd className="font-mono-tabular mt-0.5 font-medium text-[var(--color-accent-ink)]">
                    {filePreview.questionCount}
                  </dd>
                </div>
              </dl>
            </div>
          ) : null}

          <div className="mt-5 flex justify-end">
            <Button
              type="button"
              disabled={!selectedFile || Boolean(parseError) || isBusy}
              onClick={() => {
                if (selectedFile) uploadFileMutation.mutate(selectedFile);
              }}
            >
              {uploadFileMutation.isPending ? (
                <>
                  <SpinnerGap size={16} className="animate-spin" />
                  <span>Uploading & importing...</span>
                </>
              ) : (
                <span>Upload & import file</span>
              )}
            </Button>
          </div>
        </div>
      ) : (
        <form
          onSubmit={handleJsonSubmit}
          className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-6"
        >
          <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
            <label
              htmlFor="raw-bank-json"
              className="text-xs font-medium text-[var(--color-text-secondary)]"
            >
              Question bank JSON payload
            </label>
            <button
              type="button"
              onClick={() => {
                setRawJson(JSON.stringify(SAMPLE_BANK_JSON, null, 2));
                setParseError(null);
              }}
              className="text-xs font-medium text-[var(--color-accent-ink)] underline-offset-4 hover:underline"
            >
              Load sample schema
            </button>
          </div>
          <textarea
            id="raw-bank-json"
            rows={16}
            value={rawJson}
            onChange={(e) => setRawJson(e.target.value)}
            placeholder='{"book": "Physics", "author": "...", "part": 1, "part_title": "Mechanics", "chapters": [...]}'
            className="font-mono-tabular w-full rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] p-3 text-xs leading-relaxed text-[var(--color-text-primary)]"
          />
          <div className="mt-4 flex justify-end">
            <Button type="submit" disabled={!rawJson.trim() || isBusy}>
              {importJsonMutation.isPending ? (
                <>
                  <SpinnerGap size={16} className="animate-spin" />
                  <span>Importing...</span>
                </>
              ) : (
                <span>Import JSON payload</span>
              )}
            </Button>
          </div>
        </form>
      )}
    </PageReveal>
  );
}
