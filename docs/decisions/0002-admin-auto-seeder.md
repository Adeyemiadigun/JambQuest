# ADR 0002: Admin auto seeder and startup migration

- Status: Accepted
- Date: 2026-11-29

## Context

Creating the first admin required registering a normal account and then manually changing `Users.Role` in PostgreSQL. Applying migrations was also a separate command. This made local setup and fresh deployments slower and easier to get wrong.

The API already had `IUserRepository`, `IPasswordHasher`, and `IUnitOfWork`, so a bootstrap admin could be created without adding a new public endpoint or another persistence path.

## Decision

1. The API applies pending EF Core migrations at startup through `IDatabaseInitializer` before seeding.
2. `SeedAdmin:Email` and `SeedAdmin:Password` configure an optional bootstrap admin. Environment overrides are `SeedAdmin__Email` and `SeedAdmin__Password`.
3. Seeding is allowed in any environment when both values are present. It is not restricted to Development.
4. Both values absent or empty means seeding is skipped. Exactly one value, a malformed email, or a password shorter than 8 characters fails startup through `IValidateOptions<SeedAdminOptions>`.
5. `AdminSeeder` creates one `User` with `Role = Admin` and a BCrypt password hash only when the normalized email does not already exist.
6. If the email already exists, the seeder does nothing. It never promotes that account and never resets its password.
7. The initializer is an Infrastructure service invoked from `Program.cs`, not an `IHostedService` and not EF Core `HasData`.

## Alternatives considered

- **Hosted service:** similar behavior, but startup failure timing is less direct and adds lifecycle complexity.
- **EF Core `HasData`:** would put a static password hash in source and migrations, which is unsafe for configured credentials.
- **Public admin creation endpoint:** would widen the attack surface and still require authentication to bootstrap the first admin.
- **Development-only seeding:** rejected; the user chose to allow seeding in any configured environment.

## Consequences

### Positive

- Fresh installs get schema and one admin without manual SQL.
- Existing accounts are never modified by startup.
- Invalid or partial config fails fast; missing config is a safe no-op.
- Passwords and password hashes are not logged.
- The seeder uses the existing repository, hasher, and unit of work, so it does not bypass persistence rules.

### Negative

- Startup now requires a reachable database and applies migrations automatically.
- A configured seed password lives in deployment configuration and must be handled as a secret.
- A concurrent insert race between lookup and commit surfaces as a unique-index error instead of a silent no-op; this is acceptable for a single-instance bootstrap step.
