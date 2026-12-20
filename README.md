# Task Tracker API

[![CI](https://github.com/Gurmeta/task-tracker-api/actions/workflows/ci.yml/badge.svg)](https://github.com/Gurmeta/task-tracker-api/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/Gurmeta/task-tracker-api)](https://github.com/Gurmeta/task-tracker-api/releases/latest)
[![License: MIT](https://img.shields.io/github/license/Gurmeta/task-tracker-api)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/download)

A small REST API for managing tasks, built with C# and .NET 10 (ASP.NET Core Minimal API).
It is a portfolio project that shows a complete delivery pipeline around a simple service:
tests, a hardened container image, CI/CD, versioned releases and published API documentation.

**Live project page:** <https://gurmeta.github.io/task-tracker-api/>

## Highlights

- Versioned REST API with filters, search, sorting, and cursor and offset paging
- Lost update protection (`ETag` / `If-Match`) and safe retries (`Idempotency-Key`)
- Soft delete with restore, bulk operations and a history of every change
- Prometheus metrics, liveness and readiness probes, correlation ids, rate limiting
- EF Core with SQLite and versioned migrations applied at startup
- Integration tests that run against the real API with a temporary database per test
- Multi-stage Docker image: non-root user, health endpoint, data in a volume
- GitHub Actions: build, test, migration check, vulnerable-package check, image smoke test
- Tag-driven releases: versioned image on GHCR and a GitHub Release with generated notes
- Least-privilege workflows, with every third-party action pinned to a commit SHA

## Architecture

```mermaid
flowchart LR
    Client([Client]) -->|HTTP JSON| Middleware["Middleware<br/>correlation id, security headers,<br/>rate limiting"]
    Middleware --> Endpoints["Minimal API endpoints<br/>validation"]
    Endpoints --> Store["ITaskStore"]
    Store --> Ef["EfTaskStore<br/>EF Core"]
    Ef --> Db[("SQLite file")]
    Prometheus([Prometheus]) -->|/metrics| Middleware
```

Endpoints depend on the `ITaskStore` interface, so the storage can be replaced without touching them.

## Quick start

### Docker

```bash
docker run --rm -p 8080:8080 -v task-tracker-data:/data ghcr.io/gurmeta/task-tracker-api:latest
```

Pin a specific version in real use, for example `ghcr.io/gurmeta/task-tracker-api:1.0.0`.

### From source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/TaskTracker.Api
```

With `dotnet run` the API listens on `http://localhost:5074` (the examples below use port 8080, the Docker port). In Development the OpenAPI document is served at `/openapi/v1.json`.
Sample requests are in `src/TaskTracker.Api/TaskTracker.Api.http` (REST Client extension for VS Code).

### Try it

```bash
# Check that the service is up and which version is running
curl http://localhost:8080/health
curl http://localhost:8080/version

# Create a task
curl -X POST http://localhost:8080/api/v1/tasks \
  -H "Content-Type: application/json" \
  -d '{"title": "Write the docs", "priority": "High", "tags": ["docs"], "dueDate": "2026-12-31T00:00:00Z"}'

# List tasks, optionally filtered by status
curl "http://localhost:8080/api/v1/tasks?status=Todo"
```

Example response of the create call (`201 Created`):

```json
{
  "id": 1,
  "title": "Write the docs",
  "description": null,
  "status": "Todo",
  "priority": "High",
  "tags": ["docs"],
  "assignee": null,
  "createdAt": "2026-12-20T10:00:00Z",
  "dueDate": "2026-12-31T00:00:00Z",
  "updatedAt": null,
  "completedAt": null,
  "deletedAt": null,
  "version": 1
}
```

Status values are words (`Todo`, `InProgress`, `Done`), not numbers.

### Errors

Every error response is a JSON problem details document ([RFC 9457](https://www.rfc-editor.org/rfc/rfc9457)),
with `Content-Type: application/problem+json`. Validation errors also list the problems per field.

```bash
curl -i http://localhost:8080/api/v1/tasks/999
```

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Task not found",
  "status": 404,
  "detail": "Task 999 was not found.",
  "traceId": "00-dbb9c35a8df7e5faffb09776acfbb60c-d348310c05bba028-00",
  "correlationId": "dbb9c35a8df7e5faffb09776acfbb60c"
}
```

`correlationId` identifies the request in the service logs.

## API

All task endpoints are under `/api/v1`. The original address without the prefix (`/tasks`) still works.

| Method | Path                         | Success          | Errors        | Description                            |
| ------ | ---------------------------- | ---------------- | ------------- | -------------------------------------- |
| GET    | `/api/v1/tasks`              | 200              | 400           | List tasks: filter, search, sort, page |
| GET    | `/api/v1/tasks/stats`        | 200              |               | Counts by status, priority and overdue |
| GET    | `/api/v1/tasks/{id}`         | 200              | 404           | Get one task                           |
| POST   | `/api/v1/tasks`              | 201 + `Location` | 400, 422      | Create a task                          |
| PUT    | `/api/v1/tasks/{id}`         | 200              | 400, 404, 412 | Replace a task                         |
| PATCH  | `/api/v1/tasks/{id}`         | 200              | 400, 404, 412 | Change only the sent fields            |
| DELETE | `/api/v1/tasks/{id}`         | 204              | 404, 412      | Delete a task (it can be restored)     |
| POST   | `/api/v1/tasks/{id}/restore` | 200              | 404, 409, 412 | Restore a deleted task                 |
| GET    | `/api/v1/tasks/{id}/history` | 200              | 400, 404      | Changes of one task                    |
| PATCH  | `/api/v1/tasks/bulk`         | 200              | 400           | Change up to 100 tasks                 |
| DELETE | `/api/v1/tasks/bulk`         | 200              | 400           | Delete up to 100 tasks                 |
| GET    | `/api/v1/events`             | 200              | 400           | Latest changes of all tasks            |
| GET    | `/version`                   | 200              |               | Running service version                |
| GET    | `/health`, `/health/live`    | 200              |               | Liveness probe                         |
| GET    | `/health/ready`              | 200              | 503           | Readiness probe, checks the database   |
| GET    | `/metrics`                   | 200              |               | Metrics in Prometheus format           |

| Field         | Rules                                                                      |
| ------------- | -------------------------------------------------------------------------- |
| `title`       | Required, up to 100 characters                                             |
| `description` | Optional, up to 500 characters                                             |
| `status`      | `Todo`, `InProgress`, `Done`                                               |
| `priority`    | `Low`, `Medium` (default), `High`, `Critical`                              |
| `tags`        | Up to 10, each up to 24 characters; stored in lower case                   |
| `assignee`    | Optional, up to 64 characters                                              |
| `dueDate`     | Optional, ISO 8601                                                         |

`createdAt`, `updatedAt`, `completedAt`, `deletedAt` and `version` are set by the service.
Request bodies larger than 64 KB are rejected with `413`, and too many requests with `429`.

### Searching, sorting and filtering

All query parameters of `GET /api/v1/tasks` can be combined:

| Parameter               | Values                                                         | Meaning                                                |
| ----------------------- | -------------------------------------------------------------- | ------------------------------------------------------ |
| `status`, `priority`    | see above                                                      | Only tasks with this status or priority                |
| `tag`, `assignee`       | text                                                           | Only tasks with exactly this tag or assignee           |
| `search`                | text (max 100 characters)                                      | Match in title, description, assignee or tags          |
| `overdue`               | `true`                                                         | Due date in the past and not `Done`                    |
| `dueAfter`, `dueBefore` | ISO 8601 date                                                  | Due date in this range                                 |
| `includeDeleted`        | `true`                                                         | Also return deleted tasks                              |
| `sort`                  | `id` (default), `createdAt`, `updatedAt`, `dueDate`, `title`, `priority` | Tasks without a due date come last in `dueDate` |
| `order`                 | `asc` (default), `desc`                                        | Sort direction                                         |

Text is compared without regard to case for the letters A to Z.

```bash
curl "http://localhost:8080/api/v1/tasks?priority=High&tag=docs&sort=dueDate&order=desc"
curl http://localhost:8080/api/v1/tasks/stats
```

`PATCH` changes only the properties in the body, for example `{"status": "Done"}`. An empty body returns `400`.
To clear a description or a due date, use `PUT`.

### Pagination

A list returns one page of `limit` tasks (1 to 500, default 100). The `X-Total-Count` header has the number of all matching tasks.
There are two ways to get the next page:

- **Cursor:** send the `X-Next-Cursor` header of the previous response as `cursor`. The last page does not have the header.
  Tasks that are added or removed meanwhile do not make you skip or repeat others.
- **Offset:** send `offset`. It can jump to any page, but the pages shift when the list changes.

```bash
curl -i "http://localhost:8080/api/v1/tasks?sort=priority&order=desc&limit=20"
curl -i "http://localhost:8080/api/v1/tasks?sort=priority&order=desc&limit=20&cursor=<X-Next-Cursor>"
```

### Avoiding lost updates

Every response with a single task has its version in the `ETag` header. Send it back in `If-Match`, and the change
is made only if nobody else changed the task in the meantime. Otherwise the answer is `412` and nothing changes.

```bash
curl -i -X PATCH http://localhost:8080/api/v1/tasks/1 \
  -H "Content-Type: application/json" -H 'If-Match: "v1"' \
  -d '{"status": "Done"}'
```

### Safe retries

If a `POST` times out, the client cannot know whether the task was created. With an `Idempotency-Key` it can simply
try again: for 24 hours the same key and body return the original response, marked with `X-Idempotency-Replayed: true`.
The same key with a different body returns `422`.

```bash
curl -i -X POST http://localhost:8080/api/v1/tasks \
  -H "Content-Type: application/json" -H "Idempotency-Key: 5f0c1c1e" \
  -d '{"title": "Created once"}'
```

### Deleting, restoring and history

`DELETE` hides a task, and `POST .../restore` brings it back. `DELETE ...?permanent=true` removes the task together with
its history and leaves only an entry that a task with this id was removed.

`GET .../history` lists the changes with the old and the new value of each field:

```json
[
  {
    "id": 2,
    "taskId": 1,
    "taskTitle": "Write the docs",
    "action": "Updated",
    "changes": [{ "field": "status", "from": "Todo", "to": "Done" }],
    "timestamp": "2026-12-20T10:15:00Z",
    "correlationId": "9f2c5a1be0d84c6f8a7b3c2d1e0f4a5b"
  }
]
```

### Bulk operations

```bash
curl -X PATCH http://localhost:8080/api/v1/tasks/bulk \
  -H "Content-Type: application/json" \
  -d '{"ids": [1, 2, 3], "status": "Done", "addTags": ["release"]}'
```

All changes are saved together or not at all. Ids that do not exist are listed in `notFoundIds`.

## Operations

- **Probes:** use `/health/live` for liveness and `/health/ready` for readiness. Only readiness depends on the database,
  so a database problem stops the traffic but does not restart the container.
- **Metrics:** `/metrics` reports request counts and durations, .NET runtime data, rate limiting and
  `tasktracker_task_changes_total`. It needs no login, so do not publish it outside your network.
- **Tracing a request:** every response has an `X-Correlation-Id`. The same id is in the request log, in error bodies and
  in the task history. A client can send its own (letters, digits, `.`, `_`, `-`, up to 64 characters).
- **Rate limiting:** each client address has a sliding window. Probes and `/metrics` are not limited. Behind a reverse proxy
  all clients share the address of the proxy: set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`, but only if the service can be
  reached through that proxy alone, because the setting trusts the `X-Forwarded-For` header.

## Configuration

| Setting                      | Default                      | Purpose                       |
| ---------------------------- | ---------------------------- | ----------------------------- |
| `ConnectionStrings__Default` | `Data Source=tasktracker.db` | Location of the SQLite file   |
| `ASPNETCORE_HTTP_PORTS`      | `8080` in the container      | Port the service listens on   |
| `ASPNETCORE_ENVIRONMENT`     | `Production`                 | `Development` exposes OpenAPI |
| `RateLimiting__PermitLimit`  | `300`                        | Requests per window and client address, `0` = no limit |
| `RateLimiting__WindowSeconds` | `60`                        | Length of the window          |

The schema is created and updated automatically at startup through EF Core migrations.
In the container the database lives in `/data`; mount a volume there to keep your data.

```bash
ConnectionStrings__Default="Data Source=/tmp/tasks.db" dotnet run --project src/TaskTracker.Api
```

## Testing

```bash
dotnet test
```

The tests are xUnit v2 integration tests built on `WebApplicationFactory`. Each test starts the real API
with its own temporary SQLite file, so tests never share data. There are also unit tests for validation
and the data layer.

## CI/CD

Three workflows live in [`.github/workflows`](.github/workflows):

- `ci.yml` runs on pull requests and pushes to `main`. It builds, runs the tests, checks that migrations
  match the model, fails on vulnerable packages, and builds and smoke-tests the image.
  Pushes to `main` publish the `edge` and `sha-*` image tags (development builds).
- `release.yml` runs on `v*` tags. It checks the tag against the project version, runs the tests,
  publishes the versioned image and creates the GitHub Release.
- `pages.yml` runs on pushes to `main`. It exports the OpenAPI document and deploys the project page to GitHub Pages.

Pull requests never publish anything. Images are pushed with the built-in `GITHUB_TOKEN`; no personal tokens are used.

## Releases

The project follows [Semantic Versioning](https://semver.org/). The version lives in one place,
`<Version>` in `src/TaskTracker.Api/TaskTracker.Api.csproj`, and is reported by `GET /version`
and by the OpenAPI document.

Pushing a tag such as `v1.0.0` publishes these image tags:

| Tag      | Meaning                                     |
| -------- | ------------------------------------------- |
| `1.0.0`  | Exact release (use this in production)      |
| `1.0`    | Latest patch of the 1.0 line                |
| `latest` | Latest stable release                       |
| `edge`   | Latest build of `main` (not for production) |

Pre-release tags such as `v1.0.0-rc.1` publish only their own tag. See the [CHANGELOG](CHANGELOG.md)
and the [Releases page](https://github.com/Gurmeta/task-tracker-api/releases).

## Scope and limitations

This is a learning and portfolio project, not a production-ready service. On purpose, it does not have:

- **Authentication or authorization.** Every caller can read and change every task.
  Do not expose it to the internet as it is; put it behind a gateway that handles access.
- **Multiple instances.** The data is one SQLite file and the rate limit is counted in memory, so run a single instance.
  Back it up by copying the `/data` volume while the container is stopped.
- **Users or ownership.** `assignee` is plain text; tasks are not linked to an account, and the history does not say who made a change.
- **Clean-up of old data.** Deleted tasks and the history stay in the database until they are removed with `permanent=true`.

## Security

- The container runs as a non-root user, and CI fails if that changes.
- CI fails on NuGet packages with known vulnerabilities; Dependabot proposes updates weekly.
- Workflows use minimal permissions and actions pinned to commit SHAs.
- Every response has security headers, and identifiers from clients are checked before they are logged.
- No secrets are stored in the repository; configuration comes from environment variables.

To report a vulnerability, see [SECURITY.md](SECURITY.md).

## Contributing

Contributions are welcome. Please read [CONTRIBUTING.md](CONTRIBUTING.md) first.

## Project layout

```text
src/TaskTracker.Api/      Web API
tests/TaskTracker.Tests/  xUnit tests
site/                     GitHub Pages project page
docs/                     Learning notes (Bulgarian)
.github/                  Workflows, Dependabot, PR template
```

## License

[MIT](LICENSE)
