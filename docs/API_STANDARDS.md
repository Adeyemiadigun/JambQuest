# JamQuest — API Standards

## Routing
- Versioned: `api/v1/{controller}`
- RESTful resource naming (plural nouns): `/subjects`, `/attempts`, `/questions`, `/auth/register`, `/auth/login`
- Nested where it clarifies ownership: `/attempts/{attemptId}/answers`

## Responses
- Success: appropriate 2xx status, body is the resource or DTO
- Created: 201 with `Location` header
- No content: 204
- Client error: 400 (validation), 401 (auth), 403 (forbidden), 404 (not found), 409 (conflict)
- Server error: 500 (handled globally, never leaked to client)

## Error Format
All errors use RFC 7807 `ProblemDetails`:
```json
{
  "type": "https://jamquest.app/problems/validation-error",
  "title": "One or more validation errors occurred",
  "status": 400,
  "traceId": "|...",
  "errors": { "email": ["Email already registered"] }
}
```

## Pagination
```json
{
  "items": [],
  "page": 1,
  "pageSize": 20,
  "totalCount": 0,
  "totalPages": 0
}
```
Query params: `page`, `pageSize`, optional `sortBy`, `sortOrder`, `filter`.

## Headers & Content
- `Content-Type: application/json`
- `Accept: application/json`
- `Authorization: Bearer <jwt>`
- `X-Correlation-ID` for request tracing (auto-generated if missing)

## Swagger
- `/swagger` UI
- JWT bearer auth scheme registered
- XML comments enabled for endpoints

## Versioning
- URL-based: `api/v1/`
- Backward compatibility considered before v2