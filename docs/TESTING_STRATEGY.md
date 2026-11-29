# JamQuest — Testing Strategy

## Framework
xUnit. FluentAssertions optional for readability.

## Test Categories

### Unit Tests (`JamQuest.Tests/UnitTests/`)
- Domain entities and invariants (e.g., exactly one correct option, mastery threshold)
- Command/query handlers (mocked repositories)
- FluentValidation rules
- Domain services

### Integration Tests (`JamQuest.Tests/IntegrationTests/`)
- Real PostgreSQL via Testcontainers (not EF Core InMemory)
- API endpoints end-to-end
- Authentication and authorization flows
- Database persistence and migrations
- Critical workflows: register → login → start attempt → submit → dashboard

## Test Naming
- Class: `{ClassUnderTest}Tests`
- Method: `Method_Scenario_ExpectedResult`

## Guidelines
- Arrange-Act-Assert
- No testing of implementation details
- Each test independent (fresh DB container per test class or transaction rollback)
- CancellationToken passed through async calls
- Tests run in CI on every PR

## Coverage Target
- Domain layer: 100% business rules
- Application layer: handlers for all CQRS use cases
- Infrastructure: repository query correctness
- API: auth-protected endpoints, validation, error responses