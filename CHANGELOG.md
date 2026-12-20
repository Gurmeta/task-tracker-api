# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [2.0.0] - 2026-12-20

### Added

- Web console at `/`: board, list, API explorer, webhooks and metrics, in English and Bulgarian.
- Accounts: `POST /api/v1/auth/register` and `login`, `GET me`, `POST logout`. Tasks created while signed in are private.
- Webhooks with HMAC-SHA256 signatures, a delivery log, a test action and protection against server-side request forgery.
- `PATCH` with `application/merge-patch+json`: `null` clears `description`, `dueDate`, `tags` or `assignee`.
- `GET /api/v1/metrics/summary`.
- History entries have `actorName`; tasks have `ownerId`.
- A demo of the console on GitHub Pages and [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

### Changed

- **Breaking:** what a request returns now depends on who sends it. Private tasks, their history and statistics
  are only visible to their owner, and `Idempotency-Key` values are separate per user.
- **Breaking:** a request with an invalid `Authorization: Bearer` header is rejected with `401`.
- The OpenAPI document at `/openapi/v1.json` is served in every environment, not only in Development.
- `search` and `assignee` ignore case in any alphabet, not only A to Z.

### Upgrading

Two migrations run at the first start. Existing tasks, their history and idempotency keys are kept, and the tasks
are public. Set `Auth__SigningKey` (at least 32 bytes) so that sign-ins survive restarts, and serve the service over
TLS before people use accounts. Back up the `/data` volume first; going back to 1.3.0 with the upgraded database is
not supported.

## [1.3.0] - 2026-12-20

### Added

- Versioned address `/api/v1/tasks`. `/tasks` keeps working, but is no longer part of the OpenAPI document.
- Tasks have `priority` (`Low`, `Medium`, `High`, `Critical`), `tags`, `assignee`, `version` and `deletedAt`.
- `GET /tasks` filters by `priority`, `tag`, `assignee` and `dueAfter`, and sorts by `updatedAt` and `priority`. `search` also looks in tags and assignees.
- Cursor paging with `cursor` and the `X-Next-Cursor` header. Unlike `offset`, it does not skip or repeat tasks when the list changes.
- Optimistic concurrency: responses have an `ETag`, and changes with an outdated `If-Match` are rejected with `412`.
- Safe retries of `POST /tasks` with an `Idempotency-Key`.
- `POST /tasks/{id}/restore` and `includeDeleted=true` for deleted tasks.
- `PATCH /tasks/bulk` and `DELETE /tasks/bulk` for up to 100 tasks at once.
- `GET /tasks/{id}/history` and `GET /api/v1/events` with the changed fields of every change.
- `GET /health/live`, `GET /health/ready` (checks the database) and `GET /metrics` (Prometheus format, OpenTelemetry).
- `X-Correlation-Id` on every response, in error bodies, in the history and in the new request log.
- Rate limiting per client address, 300 requests per minute by default (`RateLimiting__PermitLimit`, `0` turns it off).
- Security response headers.

### Changed

- `DELETE /tasks/{id}` hides the task instead of removing it. Use `?permanent=true` to remove it for good, together with its history.
- `GET /tasks/stats` also returns `byPriority` and `deleted`.
- Numbers that are not a known field are rejected in `sort`.
- Updated NuGet packages and workflow actions.

### Upgrading

Two migrations run at the first start. Existing tasks keep their data and get priority `Medium`, no tags and version 1.
Back up the `/data` volume first. Going back to 1.2.0 with the upgraded database is not supported: that version
does not know about soft delete and would show deleted tasks again.

## [1.2.0] - 2026-11-01

### Added

- `PATCH /tasks/{id}` changes only the properties that are sent.
- `GET /tasks` supports `search`, `overdue`, `dueBefore`, `sort` and `order`.
- `GET /tasks/stats` returns the number of tasks per status and the number of overdue tasks.
- Tasks have `updatedAt` and `completedAt` timestamps (new migration `AddUpdatedAndCompletedAt`; existing tasks get `null`).

## [1.1.0] - 2026-10-19

### Added

- `GET /tasks` is paged: `limit` (1 to 500, default 100) and `offset`, with the total in the `X-Total-Count` header. Out-of-range values return `400`.
- Requests larger than 64 KB are rejected with `413`.
- A database that cannot be opened at start-up logs a clear message and exits with code 1 instead of printing a stack trace.
- Favicon, a semantic endpoint list and screen reader labels for the response codes on the project page.

### Changed

- `GET /tasks` returns at most 100 tasks when `limit` is not given. Earlier versions returned all of them.
- Every error response now has a problem details JSON body (404, malformed JSON, unknown status filter, unsupported content type, unexpected failures). Status codes are unchanged.
- The release workflow refuses tags whose commit is not on `main`.
- Dependabot uses Conventional Commit prefixes and groups the test package updates.

### Documentation

- "Scope and limitations" and an error format section in the README.
- Tests for the error response format and for the OpenAPI document not being served in Production.

## [1.0.1] - 2026-10-19

### Added

- Test coverage report in CI (job summary and downloadable artifact).
- `SECURITY.md`, `CONTRIBUTING.md`, a pull request template and `.editorconfig`.
- `/health` and `/version` requests in the sample `.http` file.
- Release info, an example request and a CI/CD section on the project page.

### Changed

- The `latest` image tag now moves only on stable releases. Builds of `main` are published as `edge` and `sha-*`.
- README rewritten with badges, an architecture diagram, quick start, configuration and release documentation.
- Updated test dependencies: `coverlet.collector`, `Microsoft.NET.Test.Sdk` and `xunit.runner.visualstudio`.

### Fixed

- The published OpenAPI document no longer lists `http://localhost:5000/` as a server.
- The architecture diagram on the project page stays readable on small screens.

## [1.0.0] - 2026-10-19

First stable release.

### Added

- REST API for tasks (create, list, filter by status, get, update, delete) built with ASP.NET Core Minimal API on .NET 10.
- Request validation with clear error responses.
- Persistence with EF Core and SQLite, including database migrations applied at startup.
- `GET /health` liveness endpoint.
- `GET /version` endpoint, and the same version in the OpenAPI document (`info.version`).
- Automated tests with xUnit and `WebApplicationFactory`.
- Multi-stage Dockerfile that runs as a non-root user and stores data in a `/data` volume.
- GitHub Actions CI: build, test, migration check, vulnerable package check, image build and smoke test.
- Container images published to GitHub Container Registry.
- API documentation site published to GitHub Pages.
- Release workflow that publishes versioned images and a GitHub Release when a `v*` tag is pushed.
- Dependabot updates for NuGet packages and GitHub Actions.

[Unreleased]: https://github.com/Gurmeta/task-tracker-api/compare/v2.0.0...HEAD
[2.0.0]: https://github.com/Gurmeta/task-tracker-api/compare/v1.3.0...v2.0.0
[1.3.0]: https://github.com/Gurmeta/task-tracker-api/compare/v1.2.0...v1.3.0
[1.2.0]: https://github.com/Gurmeta/task-tracker-api/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/Gurmeta/task-tracker-api/compare/v1.0.1...v1.1.0
[1.0.1]: https://github.com/Gurmeta/task-tracker-api/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/Gurmeta/task-tracker-api/releases/tag/v1.0.0
