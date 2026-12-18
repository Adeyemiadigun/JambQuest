# JamQuest

Gamified JAMB UTME preparation platform — topic-tagged CBT practice for Nigerian science students.

## Architecture

Clean Architecture (ASP.NET Core Web API):

- `src/JamQuest.Domain` — entities and business rules
- `src/JamQuest.Application` — CQRS commands/queries, handlers, validators
- `src/JamQuest.Infrastructure` — EF Core + PostgreSQL, repositories, Unit of Work, auth, AI embeddings
- `src/JamQuest.API` — REST endpoints, middleware, Swagger
- `src/JamQuest.Tests` — xUnit tests

Repositories stage EF Core changes only; command handlers call `IUnitOfWork.CommitAsync` once. Domain-specific repository contracts stay in Application, while the generic `Repository<T>` base is internal to Infrastructure and is never injected into handlers.

## Tech Stack

- .NET 11, C#
- ASP.NET Core Web API
- Entity Framework Core + Npgsql (PostgreSQL)
- MediatR (CQRS), FluentValidation
- Serilog, JWT access tokens + rotating refresh tokens
- Swagger/OpenAPI
- xUnit, Moq, Testcontainers
- Docker Compose for local PostgreSQL

## Database

Production: **Supabase Postgres**  
Local development: Docker Postgres (`docker-compose.yml`)

Set the connection string via environment variables or a local ignored config file. Never commit real secrets.

## Getting Started

### Prerequisites

- .NET 11 SDK
- Docker & Docker Compose (for local Postgres and Testcontainers tests)

### 1. Configure the API

```bash
cp src/JamQuest.API/appsettings.Development.json.example src/JamQuest.API/appsettings.Development.json
```

Edit `ConnectionStrings:DefaultConnection` and `Jwt:Key` (at least 32 UTF-8 bytes). Optionally set `SeedAdmin:Email` and `SeedAdmin:Password`; leave both empty to skip admin creation. `appsettings.json` contains no real secrets; `appsettings.Development.json` is gitignored for local overrides. In production, provide `ConnectionStrings__DefaultConnection`, `Jwt__Key`, `Cors__AllowedOrigins__0`, the `SeedAdmin__*` values, and the `Cloudinary__*` values via environment variables.

#### AI study notes (optional, disabled by default)

AI study-note generation (Gemini generator + verifier, YouTube video suggestions) is off unless configured. `appsettings.json` ships an `AiStudyNotes` section with `Enabled: false` and blank `GeneratorModel`/`VerifierModel` names on purpose: the feature stays unconfigured (manual study notes keep working) until an operator enables it with models verified against the API key's tier. Defaults in the section: `PassThreshold` 75, `BorderlineThreshold` 60, `PersonalDeliveryThreshold` 60, `PersonalCooldownHours` 24, `MaxPersonalGenerationsPerDayPerStudent` 5, `MaxGenerationsPerDay` 200, `MaxYouTubeSearchesPerDay` 100, `SampleQuestionCount` 12.

To enable it, set the model names and thresholds through configuration (for example `AiStudyNotes__Enabled=true`, `AiStudyNotes__GeneratorModel=<model>`, `AiStudyNotes__VerifierModel=<model>` via environment variables) and provide the Gemini key as an environment variable only — never commit keys. `IsConfigured` requires `Enabled`, a Gemini key (`AiStudyNotes:GeminiApiKey` or `GEMINI_API_KEY`), and both model names only; `YOUTUBE_API_KEY` is optional — without it, video suggestions fall back to a deterministic YouTube search-results link instead of real search candidates:

```powershell
$env:GEMINI_API_KEY = "<your-gemini-api-key>"
$env:YOUTUBE_API_KEY = "<your-youtube-data-api-v3-key>"  # optional; enables real video search
$env:AiStudyNotes__Enabled = "true"
$env:AiStudyNotes__GeneratorModel = "<verified-generator-model>"
$env:AiStudyNotes__VerifierModel = "<verified-verifier-model>"
```

While disabled or unconfigured, the AI generation endpoints (`POST /api/v1/study-notes/topic/{topicId}/generate`, `POST /api/v1/study-notes/topic/{topicId}/request-personal`) return `400`; manual note read/upsert is unaffected (once the migration below has been applied).

**Deployment order — migration first:** apply the EF Core migration `AddAiStudyNotes` to the target database *before or concurrently with* deploying code that contains AI study notes. Deploying the code first breaks existing functionality even with `Enabled=false`: student published-note and syllabus reads require the new `StudyNotes.Status` column, and the always-on generation-job worker polls the new `StudyNoteGenerationJobs` table. `Database:AutoMigrateOnStartup` is `false` in the committed production config, so the migration will not happen automatically at startup — run it explicitly (for example `dotnet ef database update`, see "Apply migrations" above). After applying it, verify the backfill: pre-existing manual study notes must read back with `Status = 'published'`. Keep `AiStudyNotes:Enabled=false` until the pilot (below) has been run and reviewed.

### 2. Start local Postgres

```bash
docker compose up -d postgres
```

### 3. Apply migrations

The API applies pending EF Core migrations automatically at startup when `Database:AutoMigrateOnStartup` is `true` (enabled in `appsettings.Development.json.example`; disabled by default in `appsettings.json` for production safety) before running the optional admin seeder. The manual command is still available when you want to migrate without starting the API:

```bash
dotnet ef database update --project src/JamQuest.Infrastructure --startup-project src/JamQuest.API
```

### 4. Run the API

```bash
dotnet run --project src/JamQuest.API
```

Swagger UI: `http://localhost:5173/swagger`  
Liveness check: `http://localhost:5173/health/live`  
Readiness check (PostgreSQL): `http://localhost:5173/health/ready`

### Bootstrap an admin

Set both `SeedAdmin:Email` and `SeedAdmin:Password` in the ignored local config, or via environment variables:

```powershell
$env:SeedAdmin__Email = "admin@example.com"
$env:SeedAdmin__Password = "local-password-at-least-8-chars"
```

Startup creates one `Admin` user when that email does not exist. If the email already exists, the seeder does nothing and never changes the existing role or password. Leaving both values empty skips seeding. Supplying only one value, an invalid email, or a password shorter than 8 characters fails startup. Passwords and password hashes are never logged.

To build and run the API in Docker as well:

```bash
docker compose up --build
```

The API container is published at `http://localhost:5173` and waits for Postgres to become healthy.

## Question Bank Import

Six owned Physics banks (1,876 questions), eight Chemistry banks (1,973 questions), and ten Biology banks (1,821 questions) are available:

- `src/JamQuest.API/SeedData/jamb_physics_part_1_chapters_1_to_6.json` — 292 questions, chapters 1–6
- `src/JamQuest.API/SeedData/jamb_physics_part_2_chapters_7_to_12.json` — 266 questions, chapters 7–12
- `src/JamQuest.API/SeedData/jamb_physics_part_3_chapters_13_to_17.json` — 276 questions, chapters 13–17
- `src/JamQuest.API/SeedData/jamb_physics_part_4_chapters_18_to_24.json` — 405 questions, chapters 18–24
- `src/JamQuest.API/SeedData/jamb_physics_part_5_chapters_25_to_29.json` — 397 questions, chapters 25–29
- `src/JamQuest.API/SeedData/jamb_physics_part_6_chapters_30_to_32.json` — 240 questions: 200 in chapters 30–32 plus 40 2019 Post-UTME bonus questions imported as their own topic
- `src/JamQuest.API/SeedData/jamb_chemistry_part_1_chapters_1_to_2.json` — 113 questions, chapters 1–2
- `src/JamQuest.API/SeedData/jamb_chemistry_part_2_chapters_3_to_5.json` — 277 questions, chapters 3–5
- `src/JamQuest.API/SeedData/jamb_chemistry_part_3_chapters_6_to_8.json` — 284 questions, chapters 6–8
- `src/JamQuest.API/SeedData/jamb_chemistry_part_4_chapters_9_to_12.json` — 318 questions, chapters 9–12
- `src/JamQuest.API/SeedData/jamb_chemistry_part_5_chapters_13_to_17.json` — 298 questions, chapters 13–17
- `src/JamQuest.API/SeedData/jamb_chemistry_part_6_chapter_18.json` — 152 questions, chapter 18
- `src/JamQuest.API/SeedData/jamb_chemistry_part_7_chapter_19.json` — 371 questions, chapter 19 (Organic Chemistry)
- `src/JamQuest.API/SeedData/jamb_chemistry_part_8_utme_2016_to_2019.json` — 160 questions: UTME 2016–2019 papers, imported as four topics (40 each)
- `src/JamQuest.API/SeedData/jamb_biology_part_1_chapters_1_to_4.json` — 173 questions, chapters 1–4
- `src/JamQuest.API/SeedData/jamb_biology_part_2_chapters_5_to_9.json` — 266 questions, chapters 5–9
- `src/JamQuest.API/SeedData/jamb_biology_part_3_chapters_10_to_12.json` — 228 questions, chapters 10–12
- `src/JamQuest.API/SeedData/jamb_biology_part_4_chapters_13_to_15.json` — 202 questions, chapters 13–15
- `src/JamQuest.API/SeedData/jamb_biology_part_5_chapters_16_to_18.json` — 201 questions, chapters 16–18
- `src/JamQuest.API/SeedData/jamb_biology_part_6_chapter_19.json` — 84 questions, chapter 19
- `src/JamQuest.API/SeedData/jamb_biology_part_7_chapters_20_to_22.json` — 201 questions, chapters 20–22
- `src/JamQuest.API/SeedData/jamb_biology_part_8_chapter_23.json` — 151 questions, chapter 23
- `src/JamQuest.API/SeedData/jamb_biology_part_9_chapter_24.json` — 185 questions, chapter 24
- `src/JamQuest.API/SeedData/jamb_biology_part_10_utme_2016_2017_2019.json` — 130 questions: UTME 2016, 2017 and 2019 papers, imported as three topics

155 chemistry questions reference diagrams. Every one carries a text `diagram_description`, and 141 of them also carry the delivered diagram art as a Cloudinary `image_url`; the remaining 14 are graphs, energy profiles and electron-shell drawings that stay text-only. The description is kept alongside the image so the question still reads correctly when an image is slow, blocked or unavailable offline. `ChemistryQuestionBankTests` fails if a diagram question has no description, if an image is attached to a non-diagram question, or if an image reference is not a Cloudinary HTTPS URL.

282 biology questions reference diagrams. Every one carries a text `diagram_description`, and 180 of them also carry the scanned figure as a Cloudinary `image_url`; the remaining 102 are figures that could not be separated cleanly from the photocopied page and stay text-only. The description is kept alongside the image for the same reason as Chemistry. `BiologyQuestionBankTests` fails if a biology diagram question has no description, if an image is attached to a non-diagram question, if an image reference is not a Cloudinary HTTPS URL, or if two questions share one image.

Import requires an authenticated user with `Role = "Admin"`. Configure `SeedAdmin:Email` and `SeedAdmin:Password` before starting the API to create the first admin automatically. If that email already exists, the seeder leaves it unchanged; promote an existing account manually in Postgres if needed.

```bash
curl -X POST http://localhost:5173/api/v1/admin/question-bank/upload \
  -H "Authorization: Bearer <admin-access-token>" \
  -F "file=@src/JamQuest.API/SeedData/jamb_physics_part_1_chapters_1_to_6.json"
```

Replace the `file` path with any of the other seed files to import the remaining chapters. Upload each file once; re-uploads are safe.

Repeated JAMB stems are kept as separate questions. Re-uploading the same file is idempotent: a question is only skipped when its exam reference and text already exist in that chapter.

Answer keys and explanations are never returned with question delivery. They are only returned after an attempt is submitted.

## Question Images

Diagram-based questions store only an image URL in `Questions.ImageUrl`. The image bytes live in Cloudinary and the phone downloads them directly from the Cloudinary CDN; the API never proxies the binary.

Configure Cloudinary through environment variables (or the ignored local config):

```powershell
$env:Cloudinary__CloudName = "your-cloud-name"
$env:Cloudinary__ApiKey = "your-api-key"
$env:Cloudinary__ApiSecret = "your-api-secret"
$env:Cloudinary__Folder = "jamquest/questions"   # optional
```

Find the question ID for an exam reference before attaching an image:

```bash
curl "http://localhost:5173/api/v1/admin/questions/lookup?examReference=1979:Q36" \
  -H "Authorization: Bearer <admin-access-token>"
```

Attach or replace one image (5 MB limit; PNG, JPEG, WEBP, or GIF):

```bash
curl -X POST http://localhost:5173/api/v1/admin/questions/412/image \
  -H "Authorization: Bearer <admin-access-token>" \
  -F "file=@C:\images\1979-q36.png"
```

Re-uploading the same question overwrites the existing Cloudinary asset under the deterministic public ID `jamquest/questions/{questionId}` instead of creating a duplicate. Remove the reference with `DELETE /api/v1/admin/questions/{id}/image`.

For a batch, create a CSV with `QuestionId,ImagePath` columns and run:

```powershell
./scripts/attach-question-images.ps1 `
  -AccessToken $env:JAMQUEST_ADMIN_TOKEN `
  -MappingFile ./question-images.csv
```

Question-bank JSON may also include `"image_url"` on any question. Imports store that URL directly, which is useful when the asset was uploaded before the bank was imported.

## Analytics

SQL topic trends work without any AI key:

```bash
curl -X POST http://localhost:5173/api/v1/admin/analytics/compute-trends/1 \
  -H "Authorization: Bearer <admin-access-token>"
```

Semantic embeddings require `Nvidia:ApiKey` (or `NVIDIA_API_KEY`) on the server. The phone client never calls NVIDIA directly.

Compute and read stored recurring-question models:

```bash
curl -X POST "http://localhost:5173/api/v1/admin/analytics/compute-question-models/1?similarityThreshold=0.82" \
  -H "Authorization: Bearer <admin-access-token>"

curl http://localhost:5173/api/v1/analytics/subjects/1/question-models \
  -H "Authorization: Bearer <access-token>"
```

The compute endpoint calls NVIDIA in batches on the server, clusters similar questions across exam years, stores the resulting models, and the read endpoint serves precomputed results to clients.

## Running Tests

Build and run the current suite:

```bash
dotnet build src/JamQuest.slnx
dotnet test src/JamQuest.slnx
```

Current suite covers domain rules, answer-key leakage, attempt persistence/scoring, refresh-token rotation, semantic clustering, JSON binding, the seeded Physics bank, and API smoke tests. The Postgres Testcontainers test runs when Docker is available and skips otherwise.

## Progress Tracker

See `docs/IMPLEMENTATION_PLAN.md` for phased milestones and key-milestone status.

## License

Private — Adeyemi Mubarak
