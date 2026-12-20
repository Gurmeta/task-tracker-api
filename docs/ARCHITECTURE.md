# Architecture

This document records the main design decisions and what each of them costs.

## Overview

```mermaid
flowchart LR
    Browser([Web console]) --> Pipeline
    Client([API client]) --> Pipeline["Pipeline<br/>correlation id, security headers,<br/>rate limit, authentication"]
    Pipeline --> Endpoints["Minimal API endpoints<br/>validation"]
    Endpoints --> Store["ITaskStore / EfTaskStore"]
    Endpoints --> Db[("SQLite<br/>EF Core")]
    Store --> Db
    Store -->|after commit| Queue["Bounded queue"]
    Queue --> Dispatcher["Background dispatcher"]
    Dispatcher -->|signed POST| Receiver([Webhook receivers])
```

One process serves the API and the static web console. There is no build step for the console: it is
plain HTML, CSS and JavaScript under `src/TaskTracker.Api/wwwroot`.

## Data and consistency

- **SQLite through EF Core.** No database server to run, and migrations are applied at startup.
  The cost: one writing transaction at a time and a single instance.
- **A change, its history entry and its idempotency record are saved in one transaction**, so none of them
  can exist without the others.
- **Optimistic concurrency.** Every task has a version, sent as `ETag`. `If-Match` and an EF concurrency token
  stop one client from silently overwriting another's change.
- **Keyset cursor.** Paging continues after the last item seen, so inserts and deletes do not shift pages.
  Offset paging is kept for jumping to a page.
- **Unicode search.** SQLite ignores case only for A to Z, so the application registers two functions that
  compare like .NET does. They cannot use an index, which is acceptable at this size.

## Accounts and visibility

- **Public and private tasks.** Anonymous requests work with public tasks; a signed-in user also sees and
  creates private ones. Tasks from before accounts existed stay public.
- **The rule lives in one place.** EF Core query filters apply it to every query, so a new endpoint cannot
  forget it. Another user's task answers `404`, not `403`, to avoid confirming that it exists.
- **Stateless JWT, valid for one hour.** Nothing to store or look up per request. The cost: sign-out only
  discards the token on the client; a copied token stays valid until it expires.
- **An invalid token is rejected, not ignored.** Treating it as anonymous would publish a task that the
  caller meant to be private.
- **No built-in secret.** Without `Auth:SigningKey` a random key is generated, so a forgotten setting signs
  everyone out on restart instead of leaving a known key in production.
- **ASP.NET Core `PasswordHasher`** instead of the full Identity system, which brings tables and pages this
  service does not use.

## Webhooks

- **Sent in the background, after the commit.** A slow receiver never slows a request, and a rolled back
  change is never announced.
- **At most once.** The queue is in memory and bounded; there are no retries, and pending events are lost on
  restart. An outbox table with a retrying worker is the next step if delivery has to be guaranteed.
- **Server-side request forgery.** Receiver URLs come from users, so the address is checked inside the
  connection callback, on the addresses actually connected to. Redirects and proxies are not used. Checking
  the URL only when it is saved would not survive a DNS answer that changes later.
- **Visibility applies here too.** Events of a private task go only to its owner's webhooks.
- **Signed with HMAC-SHA256** over the exact body. The secret has to be stored in clear text to sign with it.

## Observability

Prometheus metrics through OpenTelemetry, separate liveness and readiness probes (only readiness depends on
the database) and one correlation id in the response, the log, error bodies and the task history. The
console's Metrics view uses a small in-memory summary that starts over with the process.

## Delivery

GitHub Actions builds, tests, checks migrations and packages for known vulnerabilities, smoke-tests the
container image and publishes it to GHCR. Version tags create releases. GitHub Pages hosts the same console
with a script that answers its requests from sample data, so the demo needs no server.

## Not done, on purpose

Multiple instances, roles and administration, password reset and email verification, API keys, token
revocation and clean-up of old history. Each is reasonable for a real service and would add more than this
project needs to show.
