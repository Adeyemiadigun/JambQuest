# Biology Question Bank — Parts 1–10 Ingestion Plan

**Goal:** Load the delivered JAMB Series Remix Biology past-question bank (parts 1–9 by chapter, part 10 UTME 2016/2017/2019 papers; 1,821 questions across 27 topics) into the question bank so Biology practice, topic mastery, UTME mocks (BIO becomes available), and the mistake bank have real content.

**Status:** Implemented and imported (2026-12-14) — PR pending

**Branch:** `feature/biology-question-bank` (branched from `origin/main` at `9efd113`)

**Delivery:** one PR covering the normalized seed files, their validation tests, README bank list, and this plan. The database import is an operational step performed against the running API, not a code change.

**Architecture:** no schema change, no new endpoint, no new domain type. This reuses the existing topic-only bank format (`book` → subject resolution → `chapters` → questions) exactly as the Chemistry/Physics seeds. Delivered files use the pre-normalization remix shape (`book_title`, string `part`, `chapters`, and `exams` for part 10); normalization rewrites only the metadata envelope and converts part 10 exams into synthetic chapters 25–27 (the Chemistry part 8 precedent), preserving every question byte-for-byte at the field level.

## Delivered set (validated before normalization)

| Part | File | Chapters | Questions | Diagram questions |
|---|---|---|---|---:|
| 1 | `jamb_biology_part_1_chapters_1_to_4.json` | 1–4 | 173 | 34 |
| 2 | `jamb_biology_part_2_chapters_5_to_9.json` | 5–9 | 266 | 64 |
| 3 | `jamb_biology_part_3_chapters_10_to_12.json` | 10–12 | 228 | 33 |
| 4 | `jamb_biology_part_4_chapters_13_to_15.json` | 13–15 | 202 | 32 |
| 5 | `jamb_biology_part_5_chapters_16_to_18.json` | 16–18 | 201 | 49 |
| 6 | `jamb_biology_part_6_chapter_19.json` | 19 | 84 | 16 |
| 7 | `jamb_biology_part_7_chapters_20_to_22.json` | 20–22 | 201 | 16 |
| 8 | `jamb_biology_part_8_chapter_23.json` | 23 | 151 | 18 |
| 9 | `jamb_biology_part_9_chapter_24.json` | 24 | 185 | 12 |
| 10 | `jamb_biology_part_10_utme_2016_2017_2019.json` | exams → synthetic 25–27 | 130 | 8 |
| **Total** | | **27 topics** | **1,821** | **282** |

Validation findings: declared totals match actual counts in every file; every `correct_answer` is among its options; options are 4–5 per question; numbering is sequential per chapter; every diagram question carries a `diagram_description` (282/282, text-only — no `image_url` in this delivery, same accepted state as Chemistry's 14 text-only diagrams; diagram art can be attached later as a follow-up); no empty questions/explanations; 22 exam references repeat across different topics/texts (all import; the importer dedupes only on topic+reference+text identity, of which there are zero duplicates — expected import = 1,821). A byte-identical duplicate of part 5 (`... (1).json`) exists in Downloads and is ignored.

## Normalization

Per file, rewrite only the envelope to the Chemistry seed convention:

- `book`: `Jamb Series Remix - Past Questions and Answers on Biology` (contains "Biology" for `ImportQuestionBankCommand.ResolveSubjectCode` → `BIO`, which creates the subject on first import).
- `author` preserved; `part` as integer; `part_title` from the delivered part label (part 10: `UTME Past Questions 2016–2019`, mirroring Chemistry part 8).
- `chapters_included`, `total_chapters`, `total_questions` recomputed from actual content.
- Chapters preserved verbatim (`chapter`, `title`, `total_questions`, `questions`); part 10 exams become chapters 25/26/27 titled by their exam titles.
- Question key order mirrors Chemistry seeds: `question_number, exam_reference, question, has_diagram, diagram_description? (when present), options, correct_answer, explanation`.
- UTF-8, LF line endings, 2-space indent, trailing newline (Chemistry seed convention).

## Verification

- `BiologyQuestionBankTests` (mirrors `ChemistryQuestionBankTests`, minus image assertions): per-part chapter numbers/counts/diagram counts, subject resolution from book name, answer-key/option validity, sequential numbering, every diagram question described, whole-set totals (1,821 questions, 282 diagrams).
- `dotnet build src/JamQuest.slnx` clean; full non-Docker test filter green.
- Import operationally via `POST /api/v1/admin/question-bank/upload` per file against the running API; verify via syllabus that BIO appears with 27 topics totalling 1,821 questions, and re-import one file to confirm idempotency (0 new).

## Tracker

| # | Task | Status |
|---|---|---|
| 1 | Plan doc | DONE |
| 2 | Validate delivered files (counts, diagrams, dupes) | DONE |
| 3 | Normalize seed files into `SeedData/` | DONE |
| 4 | `BiologyQuestionBankTests` + build/test | DONE (51/51) |
| 5 | Import into DB + verify syllabus/idempotency | DONE (1,821 imported; BIO 27 topics; re-import = 0) |
| 6 | README bank list | DONE |
| 7 | Commit, push, PR | DONE (PR opened by user from compare URL) |
