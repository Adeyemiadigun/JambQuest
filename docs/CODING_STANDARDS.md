# JamQuest — Coding Standards

## General
- C# 13, .NET 11
- File-scoped namespaces
- `var` only when type is obvious from right-hand side
- PascalCase for types, methods, properties; camelCase for parameters, locals
- `readonly` where applicable
- Nullable reference types enabled (`<Nullable>enable</Nullable>`)
- Implicit usings enabled

## Domain
- Entities protect their own invariants (private setters, methods to mutate state)
- No EF Core attributes in Domain (configuration in Infrastructure via `IEntityTypeConfiguration`)
- Domain events are plain classes, raised from entities

## Application
- Commands end with `Command`, queries end with `Query`
- Handlers end with `Handler`, implement `IRequestHandler<TRequest, TResponse>`
- DTOs are `record` types
- Validation via FluentValidation `AbstractValidator<T>`
- No business logic in validators beyond field-level rules
- Repository interfaces return domain entities or DTOs, never `DbSet` directly

## Infrastructure
- EF Core entity configuration in separate `IEntityTypeConfiguration<T>` classes
- Migrations in `Infrastructure/Migrations`
- Secrets via environment variables or user secrets — never hardcoded
- Connection string named `DefaultConnection`

## API
- Controllers are thin: validate model, dispatch to MediatR, return result
- Route prefix `api/v1/{resource}`
- Global exception middleware returns `ProblemDetails`
- CancellationToken on every async method
- Swagger with JWT bearer support

## Testing
- xUnit
- Arrange-Act-Assert pattern
- Test class names: `{ClassUnderTest}Tests`
- Test method names: `Method_Scenario_ExpectedResult`
- Unit tests: domain rules, handlers (with mocks), validators
- Integration tests: real Postgres via Testcontainers, API endpoints, auth flows

## Git
- Conventional commits (`feat:`, `fix:`, `docs:`, `refactor:`, `test:`)
- Branch from `main`, PR for merges