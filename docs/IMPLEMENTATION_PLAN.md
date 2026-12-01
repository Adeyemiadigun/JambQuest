# JamQuest — Implementation Plan

## Phase 1: Solution Setup
- [x] Create solution + 5 projects (Domain, Application, Infrastructure, API, Tests)
- [x] Configure project references and NuGet packages
- [x] Set up `Directory.Build.props` for shared settings
- [x] `docker-compose.yml` for local Postgres and API
- [x] API Dockerfile + `.dockerignore`
- [x] `.gitignore`, appsettings templates
- [x] Serilog + global exception handling + ProblemDetails
- [x] Health checks

## Phase 2: Domain Layer
- [x] Entities: User, Subject, Topic, Question, QuestionOption, Attempt, AttemptAnswer, UserStreak, TopicMastery, StudyNote, QuestionReport, RefreshToken, TopicTrend, QuestionModel (topic-only syllabus; no Subtopic entity)
- [ ] Value objects (none identified yet)
- [x] Domain invariants (one correct option per question, attempt completion rules, refresh-token revocation)
- [x] Unit tests for domain rules

## Phase 3: Application Layer
- [x] Repository interfaces plus `IUnitOfWork` / `ITransaction`
- [x] CQRS contracts (commands, queries, DTOs as records)
- [x] FluentValidation validators
- [x] MediatR pipeline behaviors (validation, logging, performance)
- [x] Handlers: auth, syllabus, questions, attempts, dashboard, study notes, reports, bank upload, analytics
- [x] Unit tests for handlers (mocks), including semantic clustering

## Phase 4: Infrastructure Layer
- [x] `AppDbContext` + `IEntityTypeConfiguration<T>` mappings
- [x] EF Core initial migration + subject index correction migration
- [x] Repository implementations over an internal `Repository<T>` base
- [x] `UnitOfWork` with explicit commit and transaction boundaries
- [x] JWT service + refresh token rotation + password hashing
- [x] Question bank JSON importer command
- [x] Testcontainers Postgres integration test written (runs only when Docker is available)

## Phase 5: API Layer
- [x] Controllers (auth, syllabus, questions, attempts, dashboard, study notes, reports, bank upload, analytics)
- [x] JWT Bearer authentication + authorization policies
- [x] Swagger/OpenAPI with bearer support
- [x] CORS configuration
- [x] Global exception handling → ProblemDetails
- [x] API smoke tests (health, Swagger, unauthorized protected endpoint)
- [x] Admin semantic-model compute endpoint + client-safe read endpoint

## Phase 6: Verification & Polish
- [x] Full solution build
- [ ] All tests pass including Postgres integration tests (skipped locally: Docker daemon unavailable)
- [ ] Docker build & run from clean checkout (Docker daemon unavailable)
- [ ] Migration verification on a fresh database (integration test written but skipped locally)
- [x] README updated with run/test/import instructions
- [x] Progress tracker updated

## Progress Tracker (Key Milestones Only)

| Milestone | Status | Notes |
|-----------|--------|-------|
| Docs + solution scaffold | Complete | Architecture documents and Clean Architecture solution created |
| Domain layer + tests | Complete | Domain invariants covered by xUnit tests |
| Application layer + CQRS | Complete | Handlers, validators, pipeline behaviors, and mocked handler tests in place |
| Infrastructure + Postgres migrations | Complete (code) | Initial and index-correction migrations generated; fresh-DB apply not yet verified |
| API controllers + auth | Complete | JWT bearer, Admin policy, Swagger bearer support, CORS, ProblemDetails |
| Question bank JSON importer | Complete (payload path) | Physics parts 1–3 seeds validated: 292 + 266 + 276 questions; DB import not yet executed locally |
| Unit of Work + repository refactor | Complete | Repositories stage changes; one commit per use case; internal generic base only in Infrastructure |
| SQL analytics | Complete | Trend compute, hot topics, and overdue topics implemented |
| Semantic repetition models | Complete (code) | Server-side NVIDIA batch embeddings + clustering + precomputed read endpoint; live NVIDIA call unverified without key |
| Full test suite green | Partial | 43 tests pass and 1 Docker-gated integration test skips locally |
| Docker deployable | Code Complete | Dockerfile + Compose API service added; clean build unverified because Docker daemon unavailable |

> Track only milestones above — not every task or file change.
