# JamQuest — Database Guidelines

## Provider
PostgreSQL via Npgsql + EF Core (code-first).

## Connection
- Local: Docker Postgres (`docker-compose.yml`)
- Production: Supabase Postgres (connection string from environment)
- Never hardcode connection strings or credentials

## Conventions
- Table names: PascalCase matching entity names (or explicit via configuration)
- Column names: snake_case recommended for Postgres idioms
- Primary keys: `int` identity, named `Id`
- Foreign keys: explicit, with cascade behavior considered per relationship
- Indexes: on foreign keys, lookup fields (email, subject code), and query-filtered columns
- Unique constraints: `Users.Email`, `Subjects.Code`, `QuestionOptions.(QuestionId, OptionLetter)`
- Timestamps: `CreatedAt` and `UpdatedAt` (UTC) on audited entities
- Concurrency: `ConcurrencyToken` where optimistic locking matters (e.g., attempt submission)

## Migrations
- Code-first: `dotnet ef migrations add <Name> --project src/JamQuest.Infrastructure --startup-project src/JamQuest.API --output-dir Data/Migrations`
- Migrations folder: `src/JamQuest.Infrastructure/Data/Migrations`
- Update: `dotnet ef database update --project src/JamQuest.Infrastructure --startup-project src/JamQuest.API`
- No manual SQL in migrations unless required for safe backfill/deduplication on populated databases

## Repositories and Unit of Work
- Repository contracts are domain-specific and live in Application (e.g., `IQuestionRepository`, `IAttemptRepository`)
- No public generic `IRepository<T>` in Application
- Infrastructure may use the internal `Repository<T>` base for shared `GetByIdAsync`, `AddAsync`, and `AddRangeAsync` staging code
- Repositories stage changes only and never call `SaveChangesAsync`
- Handlers/services call `IUnitOfWork.CommitAsync` once per single-step write use case
- Use `IUnitOfWork.ExecuteInTransactionAsync` for atomic multi-step writes (compatible with Npgsql `EnableRetryOnFailure`), especially `ExecuteDeleteAsync` followed by inserts
- Read queries use `AsNoTracking` + `Select` projection

## Seed Data
- Syllabus tree + initial questions via JSON importer (admin upload endpoint)
- Not hardcoded in migrations (keeps migrations clean)