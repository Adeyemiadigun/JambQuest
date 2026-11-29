# Admin Auto Seeder Design

## Status

Proposed — awaiting user review.

## Context

JamQuest currently requires a manual two-step process before the question-bank importer can be used: register a normal account, then run SQL to set `Users.Role` to `Admin`. There is also no automatic migration step at API startup, so local setup requires a separate `dotnet ef database update` command.

The API already has the pieces needed for a safe bootstrap:

- `IUserRepository` for email lookup and user insertion
- `IPasswordHasher` backed by BCrypt with work factor 12
- `IUnitOfWork` for one explicit commit per use case
- `User` domain entity with `UserRoles.Admin`
- `AppDbContext` for EF Core migrations

## Goals

- Apply pending EF Core migrations automatically when the API starts.
- Optionally create one bootstrap admin from configuration.
- Keep credentials out of source control and logs.
- Never modify an existing account.
- Fail fast on misconfiguration without seeding anything.

## Non-goals

- No public HTTP endpoint for creating or promoting admins.
- No password reset, rotation, or role-management feature.
- No ASP.NET Identity introduction.
- No fixed/hard-coded admin credentials in committed example files.

## Decisions

1. The seeder runs in any environment when both `SeedAdmin:Email` and `SeedAdmin:Password` are configured.
2. If the configured email already exists, the seeder does nothing. It does not promote the user and does not change the password.
3. Config comes from the `SeedAdmin` section, with environment-variable overrides `SeedAdmin__Email` and `SeedAdmin__Password`.
4. If both values are absent or empty, seeding is skipped and an informational log is written.
5. If exactly one value is present, the email is invalid, or the password is shorter than 8 characters, startup fails during options validation.
6. Startup applies migrations before seeding.
7. Implementation uses an Infrastructure initializer invoked from `Program.cs`, not a hosted service or EF `HasData`.

## Architecture

### Components

- `SeedAdminOptions` in `JamQuest.Infrastructure.Options`
  - `string Email { get; set; } = string.Empty;`
  - `string Password { get; set; } = string.Empty;`

- `SeedAdminOptionsValidator` in `JamQuest.Infrastructure.Options`
  - Implements `IValidateOptions<SeedAdminOptions>`.
  - Valid config: both values absent/empty, or both present with a valid email address and password length of at least 8.
  - Invalid config: exactly one value present, malformed email, or short password.

- `IAdminSeeder` / `AdminSeeder` in `JamQuest.Infrastructure`
  - Depends on `IOptions<SeedAdminOptions>`, `IUserRepository`, `IPasswordHasher`, `IUnitOfWork`, and `ILogger<AdminSeeder>`.
  - `SeedAsync(CancellationToken ct = default)` returns a `Task`.
  - If both configured values are absent, logs and returns.
  - Normalizes the email with `Trim().ToLowerInvariant()`.
  - Calls `IUserRepository.GetByEmailAsync(normalizedEmail, ct)`.
  - If a user is found, logs and returns without calling `SetRole`, `UpdatePassword`, or `CommitAsync`.
  - Otherwise creates `new User(normalizedEmail, _passwordHasher.Hash(password), UserRoles.Admin)`.
  - Adds it via `IUserRepository.AddAsync(user, ct)`.
  - Calls `IUnitOfWork.CommitAsync(ct)` exactly once.

- `IDatabaseInitializer` / `DatabaseInitializer` in `JamQuest.Infrastructure`
  - Depends on `AppDbContext` and `IAdminSeeder`.
  - `InitializeAsync(CancellationToken ct = default)` calls `Database.MigrateAsync(ct)`, then `IAdminSeeder.SeedAsync(ct)`.

- `Program.cs`
  - After `app.Build()` and before `app.Run()`, creates a dependency-injection scope, resolves `IDatabaseInitializer`, and awaits `InitializeAsync`.
  - Uses `app.Lifetime.ApplicationStopping` as the cancellation token.

### Dependency injection

`DependencyInjection.AddInfrastructure` gains:

- `services.AddOptions<SeedAdminOptions>().Bind(configuration.GetSection("SeedAdmin")).ValidateOnStart();`
- `services.AddSingleton<IValidateOptions<SeedAdminOptions>, SeedAdminOptionsValidator>();`
- `services.AddScoped<IAdminSeeder, AdminSeeder>();`
- `services.AddScoped<IDatabaseInitializer, DatabaseInitializer>();`

## Configuration

`appsettings.Development.json.example` gains an empty section:

```json
"SeedAdmin": {
  "Email": "",
  "Password": ""
}
```

Leaving both values empty means no admin is seeded. To enable locally, set real values in the ignored `appsettings.Development.json`, or use environment variables:

```powershell
$env:SeedAdmin__Email = "admin@example.com"
$env:SeedAdmin__Password = "local-password-at-least-8-chars"
```

Passwords and password hashes are never logged.

## Error handling

- Missing/partial/invalid config is caught by `SeedAdminOptionsValidator` at startup.
- Database connection or migration errors propagate from `InitializeAsync` and prevent the API from starting.
- A duplicate email detected by the initial lookup is a no-op: the seeder logs the existing account and does not alter it. A concurrent insert race between lookup and commit is not swallowed; the unique-index violation propagates and startup fails, which is acceptable for a single-instance bootstrap step.

## Testing

### Unit tests

- `SeedAdminOptionsValidatorTests`
  - both values absent → valid
  - only email present → invalid
  - only password present → invalid
  - invalid email → invalid
  - password shorter than 8 characters → invalid
  - valid email and password → valid

- `AdminSeederTests`
  - absent config → no repository or commit calls
  - existing email → no add and no commit calls
  - new email → creates a `User` with normalized email, `Admin` role, non-empty bcrypt-style hash, and exactly one commit

### Integration test

Extend the Docker-gated `PostgresIntegrationTests` to invoke `AdminSeeder` after migrations and assert that the seeded user exists with `Role = Admin`. The test remains skipped locally when Docker is unavailable.

## Documentation

- Update `appsettings.Development.json.example` with the empty `SeedAdmin` section.
- Add a README subsection under development setup describing auto-migration, the `SeedAdmin` section, env overrides, and the no-op behavior for existing emails.
- Add ADR `docs/decisions/0002-admin-auto-seeder.md` recording the scope, existing-account behavior, and rejection of `HasData` and hosted-service approaches.

## Acceptance criteria

- `dotnet build src/JamQuest.slnx --nologo` succeeds with 0 warnings and 0 errors.
- `dotnet test src/JamQuest.slnx --nologo` passes all non-Docker tests; the Docker-gated integration test skips locally if Docker remains unavailable.
- With no `SeedAdmin` config, API startup applies migrations and skips admin creation.
- With valid `SeedAdmin` config and a fresh database, API startup creates exactly one `Admin` user.
- With valid `SeedAdmin` config and an existing email, API startup leaves that user unchanged.
- With partial or invalid config, API startup fails before seeding.
- No real password, password hash, or connection string is committed.
