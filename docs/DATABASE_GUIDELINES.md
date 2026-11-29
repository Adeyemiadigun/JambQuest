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
- Code-first: `dotnet ef migrations add <Name>`
- Migrations folder: `src/JamQuest.Infrastructure/Migrations`
- Update: `dotnet ef database update`
- No manual SQL in migrations unless unavoidable

## Repositories
- No generic repository wrapping `DbSet`
- Repository per aggregate root where it protects boundaries (e.g., `IQuestionRepository`, `IAttemptRepository`)
- Read queries use `AsNoTracking` + `Select` projection
- Transactions via `DbContext` or `IUnitOfWork` for atomic operations (e.g., submit attempt + update mastery + update streak)

## Seed Data
- Syllabus tree + initial questions via JSON importer (admin upload endpoint)
- Not hardcoded in migrations (keeps migrations clean)