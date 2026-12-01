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
- Entities: `User`, `Subject`, `Topic`, `Question`, `QuestionOption`, `Attempt`, `AttemptAnswer`, `UserStreak`, `TopicMastery`, `StudyNote`, `QuestionReport`
- Questions, attempts, study notes, trends, and mastery records are associated directly with a topic; there is no `Subtopic` entity
- Value objects where appropriate
- Domain events (future: streak milestones, mastery unlocked)
- Business invariants enforced in entities (e.g., exactly one correct option per question, mastery threshold 60% per topic)

### Application
- CQRS commands (write): RegisterUser, LoginUser, StartAttempt, SubmitAttemptAnswers, UploadQuestionBank, ReportQuestion
- `StartAttempt` can target one topic or, when no topic is selected, draw from the whole subject
- CQRS queries (read): GetSyllabus, GetQuestionsForTopic, GetAttemptDetail, GetDashboard, GetStudyNote
- FluentValidation validators
- MediatR pipeline behaviors (validation, logging, performance)
- Repository interfaces, `IUnitOfWork`, and `ITransaction` defined here

### Infrastructure
- `AppDbContext` + EF Core migrations (PostgreSQL/Npgsql)
- Repository implementations over an internal `Repository<T>` base; `UnitOfWork` owns commits and transactions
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
- Domain-specific repository contracts stay in Application; no public `IRepository<T>` is exposed to handlers
- The internal `Repository<T>` base in Infrastructure removes repeated key-lookup and staged-write code
- Repositories stage changes only; commands call `IUnitOfWork.CommitAsync` once per use case
- Delete-and-replace analytics jobs run inside `ITransaction`
- See [ADR 0001](decisions/0001-unit-of-work-and-internal-repository-base.md)