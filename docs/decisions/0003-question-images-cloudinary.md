# ADR 0003: Question images stored in Cloudinary

- Status: Accepted
- Date: 2026-12-01

## Context

Some JAMB questions depend on a diagram that cannot be represented as text. `Question.ImageUrl` already exists (max 500 characters) and is returned in question delivery, but nothing populated it and the API served no media.

Storing image bytes in PostgreSQL or in the API container is a poor fit:

- PostgreSQL row size, backup size, and query cost grow with binary payloads.
- Container filesystems are ephemeral on most hosts, so images disappear on redeploy.
- The phone client should download media directly from a CDN rather than through the API.

## Decision

1. Image bytes live in Cloudinary; PostgreSQL stores only the absolute `secure_url`.
2. Uploads happen server-side through `IImageStorageService` in Application and `CloudinaryImageStorageService` in Infrastructure. The phone never receives Cloudinary credentials.
3. Upstream calls are signed with the Cloudinary API secret (SHA-1 over sorted parameters). `overwrite=true` and `invalidate=true` are set so a re-upload replaces the asset and busts the CDN cache.
4. The Cloudinary public ID is deterministic: `{Folder}/{questionId}`. Re-uploading a question image therefore overwrites the same asset instead of creating duplicates.
5. `POST /api/v1/admin/questions/{questionId}/image` attaches an image; `DELETE` clears `ImageUrl`. Both require the `Admin` policy.
6. `image_url` is an optional field on the question-bank import JSON. Imports that provide it store the URL directly, so seed banks can reference already-hosted assets.
7. Credentials come from `Cloudinary:CloudName`, `Cloudinary:ApiKey`, and `Cloudinary:ApiSecret`, normally through environment variables (`Cloudinary__*`). They are never committed. The service fails at call time with a clear message when unconfigured; startup does not require Cloudinary so local builds and tests still run.
8. `GET /api/v1/admin/questions/lookup?examReference=...` supports mapping an image file to the right question ID without exposing answer keys.

## Alternatives considered

- **Local `wwwroot` static files:** simplest, but only safe with a persistent volume; redeploys lose files.
- **Supabase Storage:** keeps one provider, but requires a storage service key and duplicates CDN configuration already solved by Cloudinary.
- **Store bytes in PostgreSQL:** increases database size and backup cost and couples media delivery to the database.
- **Manual dashboard upload only:** workable, but error-prone at scale and does not give the API a server-side path for future admin tooling.

## Consequences

### Positive

- Small rows, small backups, and direct CDN delivery to the phone.
- Re-uploads are idempotent by public ID.
- The importer and the upload endpoint share the same `Question.ImageUrl` field.
- Image URLs are not answer keys, so question delivery can keep returning them.

### Negative

- The project now depends on an external media provider.
- Cloudinary credentials must be configured in each environment before uploads work.
- A failed database commit after a successful upload can leave an orphaned asset. This is accepted for an admin-only path; the deterministic public ID means a retry reuses that asset.
- Deleting an image only clears the database reference; the Cloudinary asset is not destroyed.

## Note: bulk backfill of a seed bank (2026-12-11)

The first bulk backfill (141 chemistry diagram images) surfaced one operational constraint worth recording. `/api/v1/admin/questions/lookup` sits on the same `Admin` controller and therefore shares the `admin-upload` rate limit (30 requests/minute) as the upload itself. A backfill that looks up each question *and* uploads it spends the budget twice. Resolve question IDs through the read-only `GET /api/v1/questions/topic/{id}` instead — it carries only the global limit (120/minute) — and keep the admin budget for uploads, paced under 30/minute with `Retry-After` handling.

Also note that exam references are not unique within a topic in the chemistry banks (duplicate pairs exist in parts 2–5), so a bulk map must key on `(topic, exam_reference, question_text)` — the importer's own dedupe identity — not on the exam reference alone.
