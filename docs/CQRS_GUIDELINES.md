# JamQuest — CQRS Guidelines

## Command vs Query Separation
- **Commands** modify state: return a result DTO or `Unit`, never query data as a side effect.
- **Queries** read data only: must not mutate state, return DTOs via projection (`Select`), use `AsNoTracking`.

## MediatR Handlers
- One handler per use case. No god handlers.
- Handler naming: `{CommandOrQueryName}Handler`
- Handler implements `IRequestHandler<TRequest, TResponse>`
- Constructor takes repository interfaces, domain services, and `IUnitOfWork` for writes — no EF Core `DbContext` directly unless justified (repositories preferred).
- Commands call `IUnitOfWork.CommitAsync` once after all changes are staged.

## Validation
- FluentValidation validators registered as `IValidator<T>`
- MediatR pipeline behavior runs validation before handler
- Validation failures return 400 with `ProblemDetails` listing field errors

## Authorization
- `[Authorize]` on controllers or policy-based in handlers
- Resource ownership validated in handler (e.g., user can only read their own attempts)
- Unauthorized → 401, Forbidden → 403

## Examples
```
Commands:
- RegisterUserCommand
- LoginUserCommand
- StartAttemptCommand
- SubmitAttemptAnswersCommand
- UploadQuestionBankCommand (admin)
- ReportQuestionCommand

Queries:
- GetSyllabusQuery (Subject → Topic)
- GetQuestionsForTopicQuery
- GetAttemptDetailQuery
- GetDashboardQuery
- GetStudyNoteQuery
```

## Pipeline Behaviors
1. `ValidationBehavior<TRequest, TResponse>` — FluentValidation
2. `LoggingBehavior<TRequest, TResponse>` — structured request/response logging (no secrets)
3. `PerformanceBehavior<TRequest, TResponse>` — execution time warning if > threshold