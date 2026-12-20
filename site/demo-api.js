// Demo mode for GitHub Pages, which can only host static files. This script answers the
// console's requests from sample data kept in the page, so nothing is sent anywhere and
// a reload starts over. It is not part of the application or its container image.
(() => {
  "use strict";

  const realFetch = window.fetch.bind(window);
  const DAY = 86_400_000;
  const iso = (days) => new Date(Date.now() + days * DAY).toISOString();
  const started = Date.now();

  let nextTaskId = 1;
  let nextEventId = 1;
  let nextHookId = 1;
  const tasks = [];
  const events = [];
  const hooks = [];
  const deliveries = [];
  const users = [];
  const replays = new Map();
  const log = [];

  function addTask(fields) {
    const task = {
      id: nextTaskId++, title: "", description: null, status: "Todo", priority: "Medium", tags: [],
      assignee: null, createdAt: iso(0), dueDate: null, updatedAt: null, completedAt: null,
      deletedAt: null, version: 1, ...fields,
    };
    tasks.push(task);
    record(task, "Created", []);
    return task;
  }

  function record(task, action, changes) {
    events.push({
      id: nextEventId++, taskId: task.id, taskTitle: action === "Purged" ? null : task.title,
      action, changes, timestamp: iso(0), correlationId: newId(),
    });
  }

  function newId() {
    return crypto.randomUUID().replaceAll("-", "");
  }

  [
    ["Review the OpenAPI document", "Check the ETag, If-Match, Idempotency-Key and cursor parameters.", "Todo", "High", ["api", "docs"], "Elena", -1],
    ["Add cursor-based pagination", "Stable paging with an opaque cursor and the X-Next-Cursor header.", "Todo", "Low", ["api", "performance"], null, 10],
    ["PostgreSQL storage adapter", "Parameterized queries and transactions behind the ITaskStore interface.", "InProgress", "Critical", ["backend", "database"], "Gurmeta", 2],
    ["Expose Prometheus metrics", "Request durations, status codes and task changes on /metrics.", "InProgress", "Medium", ["observability", "ops"], "Viktor", 5],
    ["Sign webhook deliveries", "HMAC-SHA256 signature header and protection against internal addresses.", "Done", "High", ["security", "webhooks"], "Gurmeta", -2],
    ["Optimistic concurrency with ETag", "Answer 412 Precondition Failed to an outdated If-Match.", "Done", "Medium", ["api", "concurrency"], "Gurmeta", null],
  ].forEach(([title, description, status, priority, tags, assignee, due]) =>
    addTask({
      title, description, status, priority, tags, assignee,
      dueDate: due === null ? null : iso(due), completedAt: status === "Done" ? iso(-2) : null,
    }));

  const WEIGHT = { Low: 0, Medium: 1, High: 2, Critical: 3 };
  const normalizeTags = (list) => [...new Set((list ?? []).map((x) => String(x).trim().toLowerCase()).filter(Boolean))];
  const overdue = (x) => Boolean(x.dueDate && x.status !== "Done" && Date.parse(x.dueDate) < Date.now());

  function reply(status, body, headers = {}) {
    const all = { "X-Correlation-Id": newId(), ...headers };
    if (body === undefined) return new Response(null, { status, headers: all });
    const text = typeof body === "string";
    all["Content-Type"] = text ? "text/plain" : status >= 400 ? "application/problem+json" : "application/json";
    return new Response(text ? body : JSON.stringify(body), { status, headers: all });
  }

  const problem = (status, title, detail) => reply(status, { title, status, detail });
  const notFound = () => problem(404, "Not Found", "The requested resource was not found.");
  const one = (task, status = 200, headers = {}) => reply(status, task, { ETag: `"v${task.version}"`, ...headers });

  function change(task, fields) {
    const changes = [];
    for (const [key, value] of Object.entries(fields)) {
      if (JSON.stringify(task[key]) !== JSON.stringify(value)) {
        const show = (v) => (Array.isArray(v) ? v.join(", ") : v);
        changes.push({ field: key, from: show(task[key]), to: show(value) });
        task[key] = value;
      }
    }
    if (task.status !== "Done") task.completedAt = null;
    else task.completedAt ??= iso(0);
    task.updatedAt = iso(0);
    task.version += 1;
    record(task, "Updated", changes);
    notify(changes.some((c) => c.field === "status") && task.status === "Done" ? "task.completed" : "task.updated", task);
  }

  function notify(event, task) {
    hooks.filter((h) => h.events.includes(event)).forEach((h) => deliver(h, event, task.id));
  }

  function deliver(hook, event) {
    const delivery = {
      id: newId(), webhookId: hook.id, webhookName: hook.name, url: hook.url, event,
      status: "simulated", statusCode: null, signature: `sha256=${newId()}${newId()}`, durationMs: 1, timestamp: iso(0),
    };
    deliveries.unshift(delivery);
    deliveries.length = Math.min(deliveries.length, 50);
    return delivery;
  }

  function remove(task, permanent) {
    if (permanent) {
      tasks.splice(tasks.indexOf(task), 1);
      for (let i = events.length - 1; i >= 0; i--) if (events[i].taskId === task.id) events.splice(i, 1);
      record(task, "Purged", []);
    } else {
      task.deletedAt = task.updatedAt = iso(0);
      task.version += 1;
      record(task, "Deleted", []);
    }
    notify("task.deleted", task);
  }

  function list(query) {
    const text = (query.get("search") ?? "").toLowerCase();
    const tag = (query.get("tag") ?? "").trim().toLowerCase();
    const sort = query.get("sort") ?? "id";
    const direction = query.get("order") === "desc" ? -1 : 1;
    const value = {
      id: (x) => x.id, title: (x) => x.title, priority: (x) => WEIGHT[x.priority], dueDate: (x) => x.dueDate,
      createdAt: (x) => x.createdAt, updatedAt: (x) => x.updatedAt ?? x.createdAt,
    }[sort] ?? ((x) => x.id);

    const found = tasks
      .filter((x) => query.get("includeDeleted") === "true" || !x.deletedAt)
      .filter((x) => !query.get("status") || x.status === query.get("status"))
      .filter((x) => !query.get("priority") || x.priority === query.get("priority"))
      .filter((x) => !tag || x.tags.includes(tag))
      .filter((x) => query.get("overdue") !== "true" || overdue(x))
      .filter((x) => !text || [x.title, x.description, x.assignee, ...x.tags].some((s) => s?.toLowerCase().includes(text)))
      .sort((a, b) => {
        const [va, vb] = [value(a), value(b)];
        if (va === vb) return a.id - b.id;
        if (va === null) return 1;
        if (vb === null) return -1;
        return (va < vb ? -1 : 1) * direction;
      });

    const limit = Number(query.get("limit")) || 100;
    const offset = query.get("cursor") ? Number(atob(query.get("cursor"))) : Number(query.get("offset")) || 0;
    const headers = { "X-Total-Count": String(found.length) };
    if (offset + limit < found.length) headers["X-Next-Cursor"] = btoa(String(offset + limit));
    return reply(200, found.slice(offset, offset + limit), headers);
  }

  function stats() {
    const live = tasks.filter((x) => !x.deletedAt);
    const count = (test) => live.filter(test).length;
    return {
      total: live.length,
      todo: count((x) => x.status === "Todo"),
      inProgress: count((x) => x.status === "InProgress"),
      done: count((x) => x.status === "Done"),
      overdue: count(overdue),
      byPriority: {
        low: count((x) => x.priority === "Low"), medium: count((x) => x.priority === "Medium"),
        high: count((x) => x.priority === "High"), critical: count((x) => x.priority === "Critical"),
      },
      deleted: tasks.length - live.length,
    };
  }

  function summary() {
    const byStatus = {};
    for (const entry of log) {
      const key = `${String(entry.status)[0]}xx`;
      byStatus[key] = (byStatus[key] ?? 0) + 1;
    }
    return {
      totalRequests: log.length, totalRateLimited: 0, latencyMs: { avg: 1, p95: 2 },
      byStatus, recentLogs: log.slice(-30).reverse(),
    };
  }

  function prometheus() {
    const s = stats();
    return [
      "# Sample values: the demo has no server.",
      `demo_requests_total ${log.length}`,
      `demo_tasks{status="Todo"} ${s.todo}`,
      `demo_tasks{status="InProgress"} ${s.inProgress}`,
      `demo_tasks{status="Done"} ${s.done}`,
      `demo_uptime_seconds ${Math.round((Date.now() - started) / 1000)}`,
    ].join("\n");
  }

  const publicHook = ({ secret, ...hook }) => ({ ...hook, secretHint: `…${secret.slice(-4)}` });
  const session = (user) => ({ token: "demo", tokenType: "Bearer", expiresIn: 3600, user });

  function taskRoute(method, id, action, query, headers, body) {
    const task = tasks.find((x) => x.id === id);
    if (action === "history") return reply(200, events.filter((e) => e.taskId === id).reverse());
    if (!task) return notFound();

    const ifMatch = headers.get("if-match");
    if (ifMatch && ifMatch !== "*" && ifMatch !== `"v${task.version}"`) {
      return problem(412, "Task was changed", `Task ${id} now has the ETag "v${task.version}".`);
    }
    if (action === "restore") {
      if (!task.deletedAt) return problem(409, "Task is not deleted", "There is nothing to restore.");
      task.deletedAt = null;
      task.version += 1;
      record(task, "Restored", []);
      return one(task);
    }

    const permanent = query.get("permanent") === "true";
    if (task.deletedAt && !(method === "DELETE" && permanent) && query.get("includeDeleted") !== "true") return notFound();
    if (method === "GET") return one(task);
    if (method === "DELETE") {
      remove(task, permanent);
      return reply(204);
    }

    // PATCH changes the sent fields and null clears one; PUT replaces all of them.
    const full = { description: null, dueDate: null, assignee: null, priority: "Medium", tags: [] };
    const fields = method === "PUT" ? { ...full, ...body } : { ...body };
    if ("title" in fields && !String(fields.title ?? "").trim()) return problem(400, "Validation failed", "The title cannot be empty.");
    if ("tags" in fields) fields.tags = normalizeTags(fields.tags);
    change(task, fields);
    return one(task);
  }

  function handle(method, path, query, headers, body) {
    if (path === "/health" || path === "/health/live" || path === "/health/ready") return reply(200, "Healthy");
    if (path === "/version") return reply(200, { version: "demo" });
    if (path === "/metrics") return reply(200, prometheus());
    if (path === "/api/v1/metrics/summary") return reply(200, summary());
    if (path === "/api/v1/events") return reply(200, events.slice(-(Number(query.get("limit")) || 50)).reverse());

    if (path.startsWith("/api/v1/auth/")) {
      if (path.endsWith("/logout")) return reply(204);
      let user = users.find((u) => u.email === String(body.email).toLowerCase());
      if (path.endsWith("/register")) {
        if (user) return problem(409, "Conflict", "This email is already registered.");
        user = { id: newId(), email: String(body.email).toLowerCase(), displayName: body.displayName, role: "User", createdAt: iso(0) };
        users.push(user);
        return reply(201, session(user));
      }
      return user ? reply(200, session(user)) : problem(401, "Unauthorized", "Register first: the demo keeps accounts only until you reload.");
    }

    if (path === "/api/v1/webhooks") {
      if (method === "GET") return reply(200, hooks.map(publicHook));
      if (!body.name || !/^https?:\/\//.test(body.url ?? "")) return problem(400, "Validation failed", "A name and an http(s) URL are required.");
      const hook = { id: nextHookId++, name: body.name, url: body.url, events: body.events ?? [], secret: newId(), active: true, createdAt: iso(0) };
      hooks.push(hook);
      return reply(201, { ...publicHook(hook), secret: hook.secret });
    }
    if (path === "/api/v1/webhooks/deliveries") return reply(200, deliveries);
    const webhook = path.match(/^\/api\/v1\/webhooks\/(\d+)(\/test)?$/);
    if (webhook) {
      const hook = hooks.find((h) => h.id === Number(webhook[1]));
      if (!hook) return notFound();
      if (webhook[2]) return reply(200, deliver(hook, "webhook.test"));
      hooks.splice(hooks.indexOf(hook), 1);
      return reply(204);
    }

    const route = path.replace(/^(\/api\/v1)?\/tasks/, "");
    if (route === path) return notFound();
    if (route === "" || route === "/") {
      if (method === "GET") return list(query);
      const key = headers.get("idempotency-key");
      if (key && replays.has(key)) return one(replays.get(key), 201, { "X-Idempotency-Replayed": "true" });
      const title = String(body.title ?? "").trim();
      if (!title || title.length > 100) return problem(400, "Validation failed", "The title must have 1 to 100 characters.");
      const task = addTask({ ...body, title, tags: normalizeTags(body.tags), priority: body.priority ?? "Medium" });
      notify("task.created", task);
      if (key) replays.set(key, structuredClone(task));
      return one(task, 201, { Location: `/api/v1/tasks/${task.id}` });
    }
    if (route === "/stats") return reply(200, stats());
    if (route === "/bulk") {
      const found = tasks.filter((x) => (body.ids ?? []).includes(x.id) && (!x.deletedAt || body.permanent));
      const notFoundIds = (body.ids ?? []).filter((id) => !found.some((x) => x.id === id));
      if (method === "DELETE") {
        found.forEach((x) => remove(x, body.permanent));
        return reply(200, { deletedCount: found.length, permanent: Boolean(body.permanent), notFoundIds });
      }
      found.forEach((x) => change(x, {
        status: body.status ?? x.status,
        priority: body.priority ?? x.priority,
        tags: normalizeTags([...x.tags, ...(body.addTags ?? [])]),
      }));
      return reply(200, { updatedCount: found.length, tasks: found, notFoundIds });
    }
    const match = route.match(/^\/(\d+)(?:\/(history|restore))?$/);
    return match ? taskRoute(method, Number(match[1]), match[2], query, headers, body) : notFound();
  }

  window.fetch = async (input, options = {}) => {
    const url = new URL(input, document.baseURI);
    const base = new URL(".", document.baseURI).pathname;
    const path = url.pathname.startsWith(base) ? `/${url.pathname.slice(base.length)}` : url.pathname;
    // The API description is a real file, exported next to the page when it is published.
    if (url.origin !== window.location.origin || path.startsWith("/openapi/")) return realFetch(input, options);

    const method = (options.method ?? "GET").toUpperCase();
    let body = {};
    try {
      body = options.body ? JSON.parse(options.body) : {};
    } catch {
      return problem(400, "Bad Request", "The request body is not valid JSON.");
    }
    const response = handle(method, path, url.searchParams, new Headers(options.headers), body);
    if (!path.startsWith("/health") && !path.startsWith("/metrics")) {
      log.push({ timestamp: iso(0), method, path, status: response.status, durationMs: 1, correlationId: newId() });
    }
    return response;
  };

  document.addEventListener("DOMContentLoaded", () => {
    const badge = document.createElement("a");
    badge.textContent = "Demo – sample data · Home";
    badge.href = "../";
    Object.assign(badge.style, {
      position: "fixed", left: "16px", bottom: "16px", zIndex: "50", padding: "6px 12px",
      borderRadius: "999px", background: "#1f2a44", color: "#fff", textDecoration: "none", font: "600 12px/1.4 system-ui, sans-serif",
    });
    document.body.appendChild(badge);
    // These addresses only exist on a running server.
    document.querySelectorAll('a[href="metrics"], a[href="health/ready"]').forEach((a) => a.remove());
  });
})();
