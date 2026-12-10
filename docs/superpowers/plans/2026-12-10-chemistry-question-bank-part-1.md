# Chemistry Question Bank — Part 1 (Chapters 1–2) Ingestion Plan

**Goal:** Load the first chemistry block of the JAMB Series Remix past-question bank (113 questions, chapters 1–2) into the question bank so chemistry practice, topic mastery, and the mistake bank have real content.

**Status:** Implemented and imported — PR pending

**Branch:** `feature/chemistry-question-bank-part-1` (branched from `origin/main` at `dc81eb5`).

**Delivery:** one PR at the end, covering the normalized seed file, its validation test, and this plan. The database import itself is an operational step performed against the running API, not a code change.

**Architecture:** no schema change, no new endpoint, no new domain type. This reuses the existing `POST /api/v1/admin/question-bank/upload` → `ImportQuestionBankCommand` pipeline. Chapters map 1:1 to topics under the `CHM` subject; the importer is idempotent per topic on `(exam_reference, question_text)`.

---

## Source file

`C:\Users\Adeyemi Mubarak\Downloads\jamb_chemistry_part_1_chapters_1_to_2.json` (67.3 KB, UTF-8, no BOM).

```
book_title      "JAMB Series Remix Past Questions & Answers on Chemistry (1978–2019)"
author          "Sam O. Adedara"
part            "Part 1 (Chapters 1–2)"
total_questions 113
chapters        2
  chapter 1  NATURE OF MATTER, SEPARATION OF MIXTURES                               (54 questions)
  chapter 2  PARTICULATE NATURE OF MATTER, CHEMICAL FORMULA AND EQUATIONS, LAWS OF CHEMICAL REACTION  (59 questions)
```

Per-question keys: `question_number, exam_reference, question, has_diagram, options, correct_answer, explanation`.

## Shape mismatch with the accepted contract

The importer binds to `QuestionBankImportDto` (`src/JamQuest.Application/DTOs/QuestionBankDto.cs`) using `SnakeCaseLower` + case-insensitive binding. The source file cannot be uploaded as-is: `book` is missing and `part` is a string where the DTO requires an `int`, so deserialization fails before validation runs.

| Source | Contract | Action |
|--------|----------|--------|
| `book_title` | `book` (string, ≤100) | rename; drop the year range and match the physics house style (`Jamb Series Remix - Past Questions and Answers on Chemistry`) |
| `part: "Part 1 (Chapters 1–2)"` | `part` (int) | parse the leading number → `1` |
| — | `part_title` (string) | add `"Nature of Matter & Chemical Laws"` |
| — | `chapters_included`, `total_chapters` | add `[1, 2]` and `2` for parity with the physics files (ignored by the DTO, used as bookkeeping) |
| `total_questions` | (not bound) | keep, confirmed equal to the summed chapter counts |
| — | `diagram_description` | author for the 3 questions with `has_diagram: true` |
| — | `image_url` | `null` — no diagram images exist for this block |

Every other key (`chapter`, `title`, `total_questions`, `questions`, `question_number`, `exam_reference`, `question`, `has_diagram`, `options`, `correct_answer`, `explanation`) already matches the contract.

## Data quality audit of the source

| Check | Result |
|-------|--------|
| Questions | 113 (54 + 59) — matches `total_questions` |
| Options per question | 4 or 5, all non-empty, all unique letters |
| `correct_answer` present in `options` | 113/113 (A=23, B=28, C=34, D=24, E=4) |
| Empty explanations | 0 |
| Empty exam references | 0; longest is 8 chars (`1978:Q44`) |
| Duplicate exam references inside the file | 0 |
| Longest question / explanation | 279 / 135 chars (limits are 2000 / 4000) |
| Encoding | clean UTF-8; 22 questions use real chemistry glyphs (subscripts ₂₃₄, superscripts ²³°, ⁻, ≡, ·, –) — preserved verbatim, not stripped |

**The one real gap:** three questions reference a diagram that was never delivered, and unlike every diagram question in the physics banks they carry no `diagram_description`. Without a description they are unanswerable in a text-first UI:

| Question | Reference | Why it is unanswerable as shipped |
|----------|-----------|-----------------------------------|
| ch1 #14 | `1988:Q1` | "In the experiment above…" — no experiment shown |
| ch1 #17 | `1990:Q2` | "…shown in the scheme below" — no scheme |
| ch2 #2 | `1978:Q44` | "…illustrated in the diagram" — no apparatus |

Resolution: author a `diagram_description` for each, reconstructed from the question stem, its options, and its explanation. Nothing is invented that the answer key does not already require — each description states only the apparatus or flow the correct option depends on. `has_diagram` stays `true` and `image_url` stays `null`, so the UI can render the text description today and swap in an image later without touching the data again.

## Work items

### 1. Normalized seed file

`src/JamQuest.API/SeedData/jamb_chemistry_part_1_chapters_1_to_2.json`
- Canonical shape and key order of the physics files, 2-space indent, CRLF.
- Content unchanged except the mapping in the table above plus the three diagram descriptions.

### 2. Validation test

`src/JamQuest.Tests/ChemistryQuestionBankTests.cs`, mirroring `PhysicsQuestionBankTests`:
- deserializes into `QuestionBankImportDto`;
- `Part == 1`, 2 chapters numbered 1–2, 113 questions total;
- every `correct_answer` is a key of `options`, every question has ≥4 options;
- question text, exam reference, and explanation are all non-empty;
- **new guard:** every question with `has_diagram: true` carries a non-empty `diagram_description` (the check the physics imports never had and this block would have failed).

The file is registered in `src/JamQuest.Tests/JamQuest.Tests.csproj` with the same `Link` + `CopyToOutputDirectory` entry as the physics banks.

### 3. Database import (operational)

1. Start the API (`dotnet run --project src/JamQuest.API`) against the development database (`AutoMigrateOnStartup: true`, no migration needed here).
2. Authenticate as the seeded admin (`SeedAdmin` in `appsettings.Development.json`).
3. `POST /api/v1/admin/question-bank/upload` with the normalized file as `multipart/form-data` field `file`.
4. Expect `{ "imported": 113 }`. The importer creates the `CHM` subject if absent and appends topics 1 and 2 under it, reusing any topic whose name matches exactly.
5. Re-run the upload to confirm idempotency: `{ "imported": 0 }` (identity is `exam_reference` + `question_text` per topic).

### 4. Verification

- `GET /api/v1/subjects` shows Chemistry with the two new topics.
- A student-facing topic list / practice start resolves a chemistry topic and returns questions.
- `dotnet build JamQuest.slnx --nologo` clean; `dotnet test` for `ChemistryQuestionBankTests` passes.

## Acceptance criteria

1. `jamb_chemistry_part_1_chapters_1_to_2.json` exists in `SeedData`, deserializes with the production `JsonSerializerOptions`, and satisfies every assertion in `ChemistryQuestionBankTests`.
2. All 113 questions import once, and a second import of the same file imports 0.
3. The 3 diagram questions carry a `diagram_description`; no question is shipped that cannot be answered from the visible content.
4. Chemistry topics appear under the `CHM` subject with the chapter titles as names, in chapter order.
5. No schema change, no endpoint change, no student-facing metric code touched.

## Out of scope

- Parts 2+ of the chemistry bank (separate uploads, same pipeline).
- Diagram image generation or Cloudinary upload for the three text-described questions.
- Reclassifying difficulty: the importer hard-codes `Medium` for every imported question, unchanged here.
- Fixing the chapter-2 title length (154 chars) — under the 200-char topic limit, so acceptable.

## Progress tracker

| # | Item | State |
|---|------|-------|
| 1 | Plan written before implementation | DONE |
| 2 | Branch `feature/chemistry-question-bank-part-1` | DONE |
| 3 | Normalized seed file committed to `SeedData` | DONE |
| 4 | `ChemistryQuestionBankTests` + csproj registration | DONE |
| 5 | Build + test verification | DONE — `dotnet build JamQuest.slnx` 0 warnings / 0 errors; `ChemistryQuestionBankTests` 5 passed |
| 6 | Import 113 questions into the development database | DONE — `POST /upload` → `{"imported":113}`; CHM created with topics 34 (54) and 35 (59) |
| 7 | Idempotency re-import check | DONE — second `POST /upload` → `{"imported":0}` |
| 8 | Docs update (`README.md` question-bank list) | DONE |
| 9 | Commit, push, PR | Commit `eb8d89b` pushed; PR to open from the compare link (GitHub CLI is not installed on this machine) |

### Import evidence (development database, 2026-12-10)

```
POST /api/v1/admin/question-bank/upload  → {"imported":113}
POST /api/v1/admin/question-bank/upload  → {"imported":0}

GET /api/v1/syllabus
  CHM Chemistry, 2 topics
    [34] NATURE OF MATTER, SEPARATION OF MIXTURES — 54 questions
    [35] PARTICULATE NATURE OF MATTER, CHEMICAL FORMULA AND EQUATIONS, LAWS OF CHEMICAL REACTION — 59 questions

GET /api/v1/questions/topic/34?pageSize=54 → totalCount 54
  1988:Q1 delivered with hasDiagram=true and the authored diagramDescription; no correct answer in the payload
GET /api/v1/questions/topic/35?pageSize=59 → totalCount 59
```
