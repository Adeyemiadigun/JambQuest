# ADR 0001: Unit of Work and internal generic repository base

- Status: Accepted
- Date: 2026-11-29

## Context

JamQuest uses Clean Architecture with repository interfaces in Application and EF Core implementations in Infrastructure. The first implementation let individual repositories call `SaveChangesAsync`, so one use case could commit in several places. Submitting an attempt, rotating a refresh token, and recomputing analytics all needed multiple related writes to succeed or fail together.

There was also repeated EF Core code: most repositories implemented the same `GetByIdAsync`, `AddAsync`, and `AddRangeAsync` methods against `DbSet<T>`.

## Decision

1. Application defines `IUnitOfWork` (`CommitAsync`, `BeginTransactionAsync`) and `ITransaction` (`CommitAsync`, `RollbackAsync`, async disposal).
2. Infrastructure implements `UnitOfWork` over a scoped `AppDbContext`. It is the only place that calls `SaveChangesAsync`.
3. Repository implementations stage changes only. Commands and infrastructure services call `IUnitOfWork.CommitAsync` once per use case.
4. Delete-and-replace analytics jobs call `BeginTransactionAsync` before `ExecuteDeleteAsync` and inserts, then commit through the unit of work.
5. Infrastructure has an internal `Repository<T>` base for shared key lookups and staged writes. Concrete repositories derive from it and expose only domain-specific methods through Application interfaces. There is no public `IRepository<T>` in Application.

## Alternatives considered

- **Repository-owned commits:** simple, but allows partial commits inside one use case and hides transaction boundaries.
- **Public generic repository:** removes duplication, but leaks EF-style CRUD into handlers and weakens aggregate-specific contracts.
- **Handlers using `DbContext` directly:** fewer wrappers, but bypasses repository contracts and makes handlers harder to unit test.

## Consequences

### Positive

- One explicit persistence boundary per use case.
- Atomic registration, token rotation, attempt submission, question-bank import, and analytics recompute.
- Less duplicated repository code without changing Application contracts.
- Tests can mock `IUnitOfWork` and verify a single commit.

### Negative

- Handlers must remember to call `CommitAsync`; missing it silently drops staged changes.
- `ExecuteDeleteAsync` paths must explicitly open a transaction to be atomic with later inserts.
- Concrete repositories and the generic base are internal, so integration tests use `InternalsVisibleTo("JamQuest.Tests")`.
