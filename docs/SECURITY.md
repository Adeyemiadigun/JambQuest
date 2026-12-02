# JamQuest — Security

## Authentication
- Custom JWT access tokens (short-lived, e.g., 15 min)
- Refresh tokens (longer-lived, stored hashed in DB, rotation on use)
- Password hashing: BCrypt (work factor 12)
- No ASP.NET Identity

## Authorization
- Role-based (`Student`, `Admin`) and policy-based (`Admin`, `CanUploadQuestions`, `CanViewReports`)
- Resource ownership enforced in handlers (users access only their own attempts/streaks)
- `[Authorize]` attributes on controllers or policies in application layer

## Input Protection
- FluentValidation on all incoming requests
- No mass assignment: DTOs are explicit, no automatic binding to entities
- `correct_answer` / `is_correct` never sent to client in question GET endpoints

## Secrets & Configuration
- JWT key via environment variable `JWT__KEY` or user secrets
- Connection string via `ConnectionStrings__DefaultConnection`
- No secrets in source control
- `appsettings.json` is tracked with empty secret placeholders only; `.gitignore` excludes `appsettings.Development.json`, `usersecrets`, and `.env`
- Override `AllowedHosts` in production (do not leave `"*"` exposed directly to the public internet)

## CORS
- Configured intentionally for frontend origin(s), not `AllowAnyOrigin` in production

## Logging
- No passwords, tokens, refresh tokens, or PII in logs
- Serilog structured logging with correlation IDs

## Question Bank Integrity
- Admin-only upload endpoint for JSON question bank
- Answer keys validated on import (exactly one correct option per question)
- Report endpoint for users to flag bad questions