# Chemistry Question Bank — Parts 1–3 (Chapters 1–8) Ingestion Plan

**Goal:** Load the first three blocks of the JAMB Series Remix chemistry past-question bank (674 questions, chapters 1–8) into the question bank so chemistry practice, topic mastery, and the mistake bank have real content across the whole delivered syllabus.

**Status:** Implemented and imported — PR update pending

**Branch:** `feature/chemistry-question-bank-part-1` (branched from `origin/main` at `dc81eb5`; the branch name predates parts 2–3 and is kept to avoid a second open PR for the same bank).

**Delivery:** one PR covering the three normalized seed files, their validation tests, and this plan. The database import is an operational step performed against the running API, not a code change.

**Architecture:** no schema change, no new endpoint, no new domain type. This reuses the existing `POST /api/v1/admin/question-bank/upload` → `ImportQuestionBankCommand` pipeline. Chapters map 1:1 to topics under the `CHM` subject; the importer is idempotent per topic on `(exam_reference, question_text)`.

---

## Source files

All three come from the same book and share one shape (`book_title, author, part, total_questions, chapters`, per-question `question_number, exam_reference, question, has_diagram, options, correct_answer, explanation`):

| Source (Downloads) | Part | Chapters | Questions | Diagram questions |
|---|---|---|---|---|
| `jamb_chemistry_part_1_chapters_1_to_2.json` | 1 | 1–2 | 113 (54 + 59) | 3 |
| `jamb_chemistry_part_2_chapters_3_to_5.json` | 2 | 3–5 | 277 (82 + 56 + 139) | 24 |
| `jamb_chemistry_part_3_chapters_6_to_8.json` | 3 | 6–8 | 284 (60 + 150 + 74) | 22 |
| `jamb_chemistry_part_4_chapters_9_to_12.json` | 4 | 9–12 | 318 (81 + 77 + 89 + 71) | 17 |
| `jamb_chemistry_part_5_chapters_13_to_17.json` | 5 | 13–17 | 298 (33 + 58 + 19 + 76 + 112) | 25 |
| `jamb_chemistry_part_6_chapter_18.json` | 6 | 18 | 152 | 0 |
| **Total** | | | **1442** | **91** |

Chapter titles become the topic names:

```
3  THE ATOMIC STRUCTURE, ELECTRONIC CONFIGURATION, PERIODICITY OF ELEMENTS
4  CHEMICAL BONDINGS, SHAPES OF MOLECULES
5  THE KINETIC THEORY OF MATTER, GAS LAWS
6  AIR, COMPOSITION OF AIR, ENVIRONMENTAL POLLUTION
7  WATER, SOLUTIONS, SOLUBILITY
8  ACIDS, BASES, SALTS: HYDROLYSIS OF SALTS
9  STOICHIOMETRY, QUANTITATIVE AND QUALITATIVE ANALYSIS
10 TYPES OF REACTION, OXIDATION AND REDUCTION
11 ELECTROLYTES, ELECTROLYSIS, ELECTROCHEMICAL CELLS
12 ENERGY CHANGES IN CHEMICAL AND PHYSICAL CHANGES, ENTROPY, SPONTANEITY OF REACTION
13 RATE OF CHEMICAL REACTIONS
14 CHEMICAL EQUILIBRIUM, EQUILIBRIUM CONSTANT
15 NUCLEAR CHEMISTRY, RADIOACTIVITY, NUCLEAR REACTIONS
16 NON-METALS I: HYDROGEN, OXYGEN, CARBON, PHOSPHORUS
17 NON-METALS II: CHLORINE, NITROGEN, SULPHUR, SILICON
18 METALS & THEIR COMPOUNDS
```

## Shape mismatch with the accepted contract

The importer binds to `QuestionBankImportDto` (`src/JamQuest.Application/DTOs/QuestionBankDto.cs`) using `SnakeCaseLower` + case-insensitive binding. None of the source files can be uploaded as-is: `book` is missing and `part` is a string (`"Part 2 (Chapters 3–5)"`) where the DTO requires an `int`, so deserialization fails before validation runs.

| Source | Contract | Action |
|--------|----------|--------|
| `book_title` | `book` (string, ≤100) | rename; drop the year range and match the physics house style (`Jamb Series Remix - Past Questions and Answers on Chemistry`) |
| `part: "Part 2 (Chapters 3–5)"` | `part` (int) | parse the leading number → `2` |
| — | `part_title` (string) | add per part (see below) |
| — | `chapters_included`, `total_chapters` | add for parity with the physics files (ignored by the DTO, used as bookkeeping) |
| `total_questions` | (not bound) | keep, recomputed from the chapter contents |
| — | `diagram_description` | author for every `has_diagram: true` question |
| — | `image_url` | `null` — no diagram images exist for this book |

Part titles assigned: part 1 `Nature of Matter & Chemical Laws`, part 2 `Atomic Structure, Chemical Bonding & Gas Laws`, part 3 `Air, Water, Solutions & Salts`, part 4 `Stoichiometry, Redox, Electrochemistry & Energy`, part 5 `Kinetics, Equilibrium, Nuclear & Non-metals`, part 6 `Metals & Their Compounds`.

Every other key already matches the contract.

## Data quality audit of the sources

| Check | Part 1 | Part 2 | Part 3 | Part 4 | Part 5 | Part 6 |
|---|---|---|---|---|---|---|
| Questions vs. declared totals | 113 = 113 | 277 = 277 | 284 = 284 | 318 = 318 | 298 = 298 | 152 = 152 |
| Options per question | 4–5, all non-empty | 4–5, all non-empty | 4–5, all non-empty | 4–5, all non-empty | 4–5, all non-empty | 4–5, all non-empty |
| `correct_answer` present in `options` | 113/113 | 277/277 | 284/284 | 318/318 | 298/298 | 152/152 |
| Empty explanations / exam references | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| Longest question / explanation | 279 / 135 | 270 / 207 | 262 / 161 | 454 / 178 | 279 / 165 | 314 / 164 |
| Duplicate exam references inside the file | 0 | 3 pairs (`1990:Q10`, `2011:Q5`, `2005:Q23`) | 1 pair (`2001:Q13`) | 1 pair (`1982:Q20`) | 3 pairs (`2000:Q29`, `2013:Q31`, `2014:Q31`) | 0 |
| Encoding | clean UTF-8 with real chemistry glyphs | same | same | same | same | same |

Duplicate exam references are harmless: the importer's identity is `exam_reference` + `question_text` within a topic, so two different questions sharing a reference both import. It does mean diagram descriptions must be keyed by chapter and question number, not by exam reference.

**The one real gap:** 91 questions reference a diagram that was never delivered with the book — 3 in part 1, 46 in parts 2–3, and 42 in parts 4–6 — and unlike every diagram question in the physics banks none of them had a `diagram_description`. Without one, questions such as "in the experiment above…", "which of the curves shown in fig 1…", or "the solubility curve of X is shown above" cannot be answered at all.

Resolution: each of the 91 gets an authored `diagram_description`, reconstructed from the question stem, its options and its answer key. Nothing is invented that the answer key does not already require — apparatus, graph axes, curve shapes, periodic-table positions and the numeric readings the explanation depends on are stated; everything else is left out. `has_diagram` stays `true` and `image_url` stays `null`, so the UI can render the text today and swap in an image later without touching the data again. The test suite now fails the build if a future bank ships a diagram question with no description.

## Work items

### 1. Normalized seed files

`src/JamQuest.API/SeedData/`:
- `jamb_chemistry_part_1_chapters_1_to_2.json`
- `jamb_chemistry_part_2_chapters_3_to_5.json`
- `jamb_chemistry_part_3_chapters_6_to_8.json`
- `jamb_chemistry_part_4_chapters_9_to_12.json`
- `jamb_chemistry_part_5_chapters_13_to_17.json`
- `jamb_chemistry_part_6_chapter_18.json`

Canonical shape and key order of the physics files, 2-space indent, CRLF. Content unchanged except the mapping above and the 91 diagram descriptions.

### 2. Validation tests

`src/JamQuest.Tests/ChemistryQuestionBankTests.cs` — 31 tests driven by theory data for all six files:
- part number, chapter numbers, per-chapter counts, and diagram count per bank;
- book name resolves to `CHM` (a title without "Chemistry" would silently import under another subject);
- every `correct_answer` is a key of `options`, every question has ≥4 options, all text fields non-empty;
- question numbers run 1..n per chapter;
- every `has_diagram` question has a non-empty `diagram_description` and no `image_url`;
- aggregate check: 1442 questions and 91 diagram questions across the six banks.

The files are registered in `src/JamQuest.Tests/JamQuest.Tests.csproj` with the same `Link` + `CopyToOutputDirectory` entries as the physics banks.

### 3. Database import (operational)

1. Start the API (`dotnet run --project src/JamQuest.API`) against the development database (`AutoMigrateOnStartup: true`, no migration needed).
2. Authenticate as the seeded admin (`SeedAdmin` in `appsettings.Development.json`).
3. `POST /api/v1/admin/question-bank/upload` once per file, `multipart/form-data` field `file`.
4. Re-upload each file to confirm idempotency.

### 4. Verification

- `GET /api/v1/syllabus` lists `CHM` with 8 topics and 674 questions.
- `GET /api/v1/questions/topic/{id}` returns the expected totals and includes `diagramDescription` on diagram questions, with no answer key in the payload.
- `dotnet build JamQuest.slnx --nologo` clean; the non-Docker test suite green.

## Acceptance criteria

1. All three `jamb_chemistry_part_*` files exist in `SeedData`, deserialize with the production `JsonSerializerOptions`, and satisfy every assertion in `ChemistryQuestionBankTests`.
2. All 674 questions import exactly once; a second import of any file imports 0.
3. All 49 diagram questions carry a `diagram_description`; no question ships that cannot be answered from visible content.
4. Chemistry topics appear under `CHM` with the chapter titles as names, in chapter order.
5. No schema change, no endpoint change, no student-facing metric code touched.

## Out of scope

- Parts 4+ of the chemistry bank (separate uploads, same pipeline).
- Diagram image generation or Cloudinary upload for the 49 text-described questions.
- Reclassifying difficulty: the importer hard-codes `Medium` for every imported question, unchanged here.
- Rewriting chapter titles (e.g. "CHEMICAL BONDINGS"): they are the author's wording and match the book's contents page.

## Progress tracker

| # | Item | State |
|---|------|-------|
| 1 | Plan written before implementation | DONE |
| 2 | Branch `feature/chemistry-question-bank-part-1` | DONE |
| 3 | Normalized seed files committed to `SeedData` | DONE — 6 files, 1442 questions |
| 4 | `ChemistryQuestionBankTests` + csproj registration | DONE — 31 tests |
| 5 | Build + test verification | DONE — build 0 warnings / 0 errors; chemistry tests 31 passed |
| 6 | Import into the development database | DONE — 113 + 277 + 284 + 318 + 298 + 152 imported |
| 7 | Idempotency re-import check | DONE — 0 on re-upload for all six files |
| 8 | Docs update (`README.md` question-bank list) | DONE |
| 9 | Commit, push, PR | Commits `f8e53bb` (part 1), `199b72d` (parts 2–3) pushed; parts 4–6 pending commit/push |

### Import evidence (development database)

```
POST /api/v1/admin/question-bank/upload  part 1  → {"imported":113}   re-upload → {"imported":0}
POST /api/v1/admin/question-bank/upload  part 2  → {"imported":277}   re-upload → {"imported":0}
POST /api/v1/admin/question-bank/upload  part 3  → {"imported":284}   re-upload → {"imported":0}
POST /api/v1/admin/question-bank/upload  part 4  → {"imported":318}   re-upload → {"imported":0}
POST /api/v1/admin/question-bank/upload  part 5  → {"imported":298}   re-upload → {"imported":0}
POST /api/v1/admin/question-bank/upload  part 6  → {"imported":152}   re-upload → {"imported":0}

GET /api/v1/syllabus
  CHM Chemistry, 18 topics, 1442 questions
    [34] NATURE OF MATTER, SEPARATION OF MIXTURES — 54
    [35] PARTICULATE NATURE OF MATTER, CHEMICAL FORMULA AND EQUATIONS, LAWS OF CHEMICAL REACTION — 59
    [36] THE ATOMIC STRUCTURE, ELECTRONIC CONFIGURATION, PERIODICITY OF ELEMENTS — 82
    [37] CHEMICAL BONDINGS, SHAPES OF MOLECULES — 56
    [38] THE KINETIC THEORY OF MATTER, GAS LAWS — 139
    [39] AIR, COMPOSITION OF AIR, ENVIRONMENTAL POLLUTION — 60
    [40] WATER, SOLUTIONS, SOLUBILITY — 150
    [41] ACIDS, BASES, SALTS: HYDROLYSIS OF SALTS — 74
    [42] STOICHIOMETRY, QUANTITATIVE AND QUALITATIVE ANALYSIS — 81
    [43] TYPES OF REACTION, OXIDATION AND REDUCTION — 77
    [44] ELECTROLYTES, ELECTROLYSIS, ELECTROCHEMICAL CELLS — 89
    [45] ENERGY CHANGES IN CHEMICAL AND PHYSICAL CHANGES, ENTROPY, SPONTANEITY OF REACTION — 71
    [46] RATE OF CHEMICAL REACTIONS — 33
    [47] CHEMICAL EQUILIBRIUM, EQUILIBRIUM CONSTANT — 58
    [48] NUCLEAR CHEMISTRY, RADIOACTIVITY, NUCLEAR REACTIONS — 19
    [49] NON-METALS I: HYDROGEN, OXYGEN, CARBON, PHOSPHORUS — 76
    [50] NON-METALS II: CHLORINE, NITROGEN, SULPHUR, SILICON — 112
    [51] METALS & THEIR COMPOUNDS — 152

GET /api/v1/questions/topic/38 → 139 items, 10 diagram questions with descriptions, no answer key
GET /api/v1/questions/topic/40 → 150 items, 13 diagram questions on page 1 with descriptions
GET /api/v1/questions/topic/44 → 89 items, 5 diagram questions with descriptions, no answer key
```
