# JamQuest — Agent Operating Context

## Project Overview
JamQuest is a topic-tagged JAMB UTME CBT practice platform for Nigerian science students. Built with Clean Architecture in ASP.NET Core.

**Stack**: C# 13 / .NET 11, ASP.NET Core Web API, EF Core + PostgreSQL (Supabase), MediatR (CQRS), FluentValidation, Serilog, JWT Auth + refresh tokens, xUnit, Docker.

## Solution Layout
```
src/
├── JamQuest.Domain          # Entities, value objects, domain events, domain services
├── JamQuest.Application     # CQRS handlers, validators, DTOs, repository interfaces
├── JamQuest.Infrastructure  # EF Core DbContext, repositories, JWT, password hashing
├── JamQuest.API             # Controllers, middleware, Swagger, DI registration
└── JamQuest.Tests           # Unit + integration tests (xUnit)
```

## Key Conventions
- **No business logic in controllers** — controllers dispatch to MediatR only.
- **No generic repositories** — repositories only where they protect aggregate boundaries.
- **No anemic domain models** — invariants enforced in entities/value objects.
- **No hardcoded secrets** — use environment variables / user secrets.
- **UTC timestamps** everywhere.
- **ProblemDetails** for errors.
- **CancellationToken** propagated through all async calls.
- **MediatR pipeline behaviors** for validation, logging, performance.
- **Test first where practical** — domain rules and handlers have unit tests; critical flows have integration tests with Testcontainers + real Postgres.

## Question Bank Workflow
- Questions are owned in Postgres (Route B).
- Admin uploads JSON with the topic-only hierarchy (syllabus → topics → questions); each question belongs directly to a topic.
- No dependency on ALOC/SdashAPI for the bank (avoids vendor lock-in and ToS restrictions).

## Auth
- Custom email/password + JWT access tokens + refresh token rotation.
- Not ASP.NET Identity.

## When You're Unsure
Check `docs/` for spec, architecture, coding standards, CQRS guidelines, API standards, database guidelines, security, and testing strategy before implementing.