# JamQuest — Architecture

## Pattern
Clean Architecture with CQRS (MediatR). Dependency flows inward: API → Application ← Domain ← Infrastructure.

```
JamQuest.API          (entry point, controllers, middleware)
JamQuest.Application  (use cases, CQRS handlers, DTOs, interfaces)
JamQuest.Domain       (entities, value objects, domain events, business rules)
JamQuest.Infrastructure (EF Core, Postgres, repositories, JWT, password hashing)
JamQuest.Tests        (unit + integration tests)
```

## Dependency Rules
- `Domain` depends on nothing.
- `Application` depends on `Domain` only.
- `Infrastructure` depends on `Domain` and `Application`.
- `API` depends on `Application` and `Infrastructure` (for DI composition root).
- `Tests` depends on all as needed.

## Layer Responsibilities

### Domain
- Entities: `User`, `Subject`, `Topic`, `Subtopic`, `Question`, `QuestionOption`, `Attempt`, `AttemptAnswer`, `UserStreak`, `SubtopicMastery`, `StudyNote`, `QuestionReport`
- Value objects where appropriate
- Domain events (future: streak milestones, mastery unlocked)
- Business invariants enforced in entities (e.g., exactly one correct option per question, mastery threshold 60%)

### Application
- CQRS commands (write): RegisterUser, LoginUser, StartAttempt, SubmitAttemptAnswers, UploadQuestionBank, ReportQuestion
- CQRS queries (read): GetSyllabus, GetQuestionsForSubtopic, GetAttemptDetail, GetDashboard, GetStudyNote
- FluentValidation validators
- MediatR pipeline behaviors (validation, logging, performance)
- Repository interfaces defined here

### Infrastructure
- `AppDbContext` + EF Core migrations (PostgreSQL/Npgsql)
- Repository implementations
- JWT token service, refresh token rotation, password hashing (BCrypt)
- Question bank JSON importer
- Connection string from configuration (Supabase Postgres in prod, Docker Postgres locally)

### API
- ASP.NET Core controllers (minimal, dispatch to MediatR)
- Global exception handling → `ProblemDetails`
- Swagger/OpenAPI
- Authentication (JWT Bearer) + authorization policies
- CORS
- Health checks
- DI registration (composition root)

## Database
- PostgreSQL (Supabase in production)
- Code-first EF Core migrations
- UTC timestamps (`created_at`, `updated_at`)
- Proper indexes, foreign keys, unique constraints
- No generic repository anti-pattern