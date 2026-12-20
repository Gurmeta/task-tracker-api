(() => {
  "use strict";

  const I18N = {
    bg: {
      "nav.board": "Табло",
      "nav.list": "Списък",
      "nav.explorer": "API Explorer",
      "nav.webhooks": "Webhooks",
      "nav.metrics": "Метрики",
      "cta.newTask": "Нова задача",
      "hero.kicker": "REST API v2.0 · OpenAPI 3.1 · RFC 9457",
      "hero.title": "Прецизно управление на задачи и API контрол",
      "hero.lead": "Пълен CRUD с JSON Merge Patch, оптимистична конкурентност (ETag), cursor пагинация, история на промените, HMAC webhooks и наблюдение в реално време.",
      "hero.openExplorer": "Отвори API Explorer",
      "hero.openApi": "OpenAPI JSON",
      "kpi.total": "Общо задачи",
      "kpi.todo": "За изпълнение",
      "kpi.progress": "В процес",
      "kpi.done": "Завършени",
      "kpi.overdue": "Просрочени",
      "kpi.critical": "Критични",
      "filter.search": "Търсене по заглавие, описание или таг...",
      "filter.allPriorities": "Всички приоритети",
      "filter.tag": "Таг (напр. api)",
      "filter.overdue": "Само просрочени",
      "filter.deleted": "Покажи изтрити",
      "sort.idAsc": "Сортирай: ID ↑",
      "sort.idDesc": "Сортирай: ID ↓",
      "sort.priorityDesc": "Приоритет: Най-висок",
      "sort.dueAsc": "Краен срок: Най-близък",
      "sort.dueDesc": "Краен срок: Най-далечен",
      "sort.titleAsc": "Заглавие: A–Z",
      "sort.updatedDesc": "Последно обновени",
      "theme.silver": "Сребро",
      "theme.champagne": "Шампанско",
      "theme.graphite": "Графит",
      "auth.button": "Вход",
      "auth.title": "Профил и автентикация",
      "auth.signedInAs": "Влезли сте като",
      "auth.memNote": "Токенът се пази единствено в паметта на страницата (Bearer Authorization).",
      "auth.logout": "Изход",
      "auth.login": "Вход",
      "auth.register": "Регистрация",
      "auth.name": "Име",
      "auth.email": "Имейл",
      "auth.password": "Парола (мин. 10 символа)",
      "auth.publicNote": "Без вход работите в общото публично работно пространство.",
      "bulk.status": "Статус...",
      "bulk.priority": "Приоритет...",
      "bulk.tag": "Добави таг",
      "bulk.apply": "Приложи",
      "bulk.delete": "Изтрий избраните",
      "bulk.cancel": "Откажи",
      "bulk.selected": "Избрани:",
      "col.todo": "За изпълнение",
      "col.progress": "В процес",
      "col.done": "Завършени",
      "list.title": "Всички задачи",
      "list.exportCsv": "Експорт CSV",
      "list.exportJson": "Експорт JSON",
      "list.limit": "Лимит",
      "list.prev": "Предишна",
      "list.next": "Следваща",
      "th.title": "Заглавие",
      "th.status": "Статус",
      "th.priority": "Приоритет",
      "th.tags": "Тагове",
      "th.due": "Срок",
      "th.actions": "Действия",
      "exp.endpoints": "Ендпойнти",
      "exp.send": "Изпрати заявка",
      "exp.url": "Пълен URL / път с query параметри",
      "exp.idempotency": "Idempotency-Key (по избор за POST)",
      "exp.ifMatch": "If-Match ETag (по избор за PUT/PATCH)",
      "exp.correlation": "X-Correlation-Id (по избор)",
      "exp.body": "JSON тяло на заявката",
      "exp.curl": "cURL команда",
      "exp.copy": "Копирай",
      "exp.noReq": "Няма изпратена заявка",
      "exp.noHeaders": "(няма допълнителни хедъри)",
      "exp.emptyBody": "(празно тяло)",
      "wh.title": "Абонаменти за Webhooks",
      "wh.name": "Име",
      "wh.url": "Целеви URL (http/https)",
      "wh.events": "Събития",
      "wh.add": "Добави Webhook",
      "wh.deliveries": "Логове на доставки",
      "wh.testSim": "Тест",
      "wh.emptyHooks": "Няма регистрирани webhook абонаменти.",
      "wh.emptyDeliveries": "Още няма доставки. Натиснете „Тест“ или променете задача.",
      "events.title": "История на промените (Audit Feed)",
      "events.empty": "Няма записани събития.",
      "m.requests": "Общо заявки",
      "m.avg": "Средна латентност",
      "m.p95": "P95 латентност",
      "m.healthTitle": "Здравни проверки и разпределение",
      "m.openRaw": "Отвори суров вид",
      "m.logsTitle": "Последни структурирани заявки",
      "m.thTime": "Време",
      "m.thMethod": "Метод",
      "m.thPath": "Път",
      "m.thStatus": "Статус",
      "m.thDuration": "Време (ms)",
      "footer.storage": "SQLite съхранение чрез EF Core",
      "create.title": "Нова задача",
      "create.fieldTitle": "Заглавие *",
      "create.phTitle": "напр. Добави JWT middleware",
      "create.fieldDesc": "Описание",
      "create.phDesc": "Контекст, критерии за приемане...",
      "create.fieldDue": "Краен срок",
      "create.fieldTags": "Тагове (със запетая)",
      "create.fieldAssignee": "Изпълнител",
      "create.fieldIdem": "Idempotency-Key (по избор)",
      "create.phIdem": "предотвратява дублиране при повторен опит",
      "create.submit": "Създай задача",
      "drawer.clearNull": "Изчисти (null)",
      "drawer.clear": "Изчисти",
      "drawer.save": "Запази (PATCH + ETag)",
      "drawer.testStale": "Тествай 412 ETag",
      "drawer.restore": "Възстанови",
      "drawer.deleteSoft": "Изтрий (Soft)",
      "drawer.deletePerm": "Изтрий завинаги",
      "drawer.history": "История на промените",
      "drawer.noHistory": "Все още няма записана история.",
      "common.refresh": "Обнови",
      "common.close": "Затвори",
      "common.cancel": "Отказ",
      "common.open": "Отвори",
      "common.delete": "Изтрий",
      "common.noDue": "Без срок",
      "common.deleted": "Изтрита",
      "common.private": "Лична",
      "wh.secretOnce": "Ключ за подписа (показва се само веднъж)",
      "toast.sessionExpired": "Сесията изтече. Влезте отново.",
      "empty.col": "Няма задачи в тази колона.",
      "empty.list": "Няма задачи, отговарящи на филтрите.",
      "list.records": "записа (X-Total-Count)",
      "toast.moved": "Задача #{id} преместена в {status}",
      "toast.created": "Създадена задача #{id}",
      "toast.replayed": "Върнат кеширан отговор (Idempotency-Key)",
      "toast.updated": "Задача #{id} обновена (v{v})",
      "toast.restored": "Задача #{id} е възстановена",
      "toast.softDeleted": "Задачата е преместена в кошчето (soft delete)",
      "toast.permDeleted": "Задачата е изтрита окончателно",
      "toast.bulkUpdated": "Обновени са {n} задачи",
      "toast.bulkDeleted": "Изтрити са {n} задачи",
      "toast.whAdded": "Webhook абонаментът е добавен",
      "toast.whDeleted": "Webhook премахнат",
      "toast.whTested": "Записана е подписана HMAC тестова доставка",
      "toast.curlCopied": "cURL командата е копирана",
      "toast.copyFail": "Копирането не е налично в този браузър",
      "toast.welcome": "Добре дошли, {name}",
      "toast.loggedOut": "Излязохте от профила",
      "toast.clearDesc": "Описанието ще бъде изчистено (null) при запис",
      "toast.clearDue": "Крайният срок ще бъде изчистен (null) при запис",
      "toast.clearAssignee": "Изпълнителят ще бъде изчистен (null) при запис",
      "locale": "bg-BG",
      "page.cursor": "Cursor страница {p}{more}",
      "page.more": " · Има следваща",
      "page.end": " · Край",
      "page.offset": "Страница {p} от {t} ({total} общо)",
      "toast.sameOriginOnly": "По съображения за сигурност API Explorer приема само локални пътища (започващи с /).",
    },
    en: {
      "nav.board": "Board",
      "nav.list": "List",
      "nav.explorer": "API Explorer",
      "nav.webhooks": "Webhooks",
      "nav.metrics": "Metrics",
      "cta.newTask": "New Task",
      "hero.kicker": "REST API v2.0 · OpenAPI 3.1 · RFC 9457",
      "hero.title": "Precision task management and API control",
      "hero.lead": "Full CRUD with JSON Merge Patch, optimistic concurrency (ETag), cursor pagination, audit history, HMAC webhooks, and live observability.",
      "hero.openExplorer": "Open API Explorer",
      "hero.openApi": "OpenAPI JSON",
      "kpi.total": "Total tasks",
      "kpi.todo": "To do",
      "kpi.progress": "In progress",
      "kpi.done": "Done",
      "kpi.overdue": "Overdue",
      "kpi.critical": "Critical",
      "filter.search": "Search title, description, or tag...",
      "filter.allPriorities": "All priorities",
      "filter.tag": "Tag (e.g. api)",
      "filter.overdue": "Overdue only",
      "filter.deleted": "Show deleted",
      "sort.idAsc": "Sort: ID ↑",
      "sort.idDesc": "Sort: ID ↓",
      "sort.priorityDesc": "Priority: Highest",
      "sort.dueAsc": "Due date: Soonest",
      "sort.dueDesc": "Due date: Latest",
      "sort.titleAsc": "Title: A–Z",
      "sort.updatedDesc": "Recently updated",
      "theme.silver": "Silver",
      "theme.champagne": "Champagne",
      "theme.graphite": "Graphite",
      "auth.button": "Sign in",
      "auth.title": "Account & Authentication",
      "auth.signedInAs": "Signed in as",
      "auth.memNote": "Token is held strictly in page memory (Bearer Authorization).",
      "auth.logout": "Sign out",
      "auth.login": "Sign in",
      "auth.register": "Register",
      "auth.name": "Display name",
      "auth.email": "Email",
      "auth.password": "Password (min 10 characters)",
      "auth.publicNote": "Without signing in you work in the shared public workspace.",
      "bulk.status": "Status...",
      "bulk.priority": "Priority...",
      "bulk.tag": "Add tag",
      "bulk.apply": "Apply",
      "bulk.delete": "Delete selected",
      "bulk.cancel": "Cancel",
      "bulk.selected": "Selected:",
      "col.todo": "To do",
      "col.progress": "In progress",
      "col.done": "Done",
      "list.title": "All tasks",
      "list.exportCsv": "Export CSV",
      "list.exportJson": "Export JSON",
      "list.limit": "Limit",
      "list.prev": "Previous",
      "list.next": "Next",
      "th.title": "Title",
      "th.status": "Status",
      "th.priority": "Priority",
      "th.tags": "Tags",
      "th.due": "Due",
      "th.actions": "Actions",
      "exp.endpoints": "Endpoints",
      "exp.send": "Send Request",
      "exp.url": "Full URL / path with query parameters",
      "exp.idempotency": "Idempotency-Key (optional for POST)",
      "exp.ifMatch": "If-Match ETag (optional for PUT/PATCH)",
      "exp.correlation": "X-Correlation-Id (optional)",
      "exp.body": "JSON request body",
      "exp.curl": "cURL command",
      "exp.copy": "Copy",
      "exp.noReq": "No request sent yet",
      "exp.noHeaders": "(no extra headers)",
      "exp.emptyBody": "(empty body)",
      "wh.title": "Webhook Subscriptions",
      "wh.name": "Name",
      "wh.url": "Target URL (http/https)",
      "wh.events": "Events",
      "wh.add": "Add Webhook",
      "wh.deliveries": "Delivery Logs",
      "wh.testSim": "Test",
      "wh.emptyHooks": "No webhook subscriptions registered.",
      "wh.emptyDeliveries": "No deliveries yet. Click Test or modify a task.",
      "events.title": "Change History (Audit Feed)",
      "events.empty": "No recorded events.",
      "m.requests": "Total requests",
      "m.avg": "Average latency",
      "m.p95": "P95 latency",
      "m.healthTitle": "Health Probes & Status Breakdown",
      "m.openRaw": "Open raw",
      "m.logsTitle": "Recent Structured Requests",
      "m.thTime": "Time",
      "m.thMethod": "Method",
      "m.thPath": "Path",
      "m.thStatus": "Status",
      "m.thDuration": "Duration (ms)",
      "footer.storage": "SQLite storage through EF Core",
      "create.title": "New Task",
      "create.fieldTitle": "Title *",
      "create.phTitle": "e.g. Add JWT middleware",
      "create.fieldDesc": "Description",
      "create.phDesc": "Context, acceptance criteria...",
      "create.fieldDue": "Due date",
      "create.fieldTags": "Tags (comma-separated)",
      "create.fieldAssignee": "Assignee",
      "create.fieldIdem": "Idempotency-Key (optional)",
      "create.phIdem": "prevents duplicates on retries",
      "create.submit": "Create task",
      "drawer.clearNull": "Clear (null)",
      "drawer.clear": "Clear",
      "drawer.save": "Save (PATCH + ETag)",
      "drawer.testStale": "Test 412 ETag",
      "drawer.restore": "Restore",
      "drawer.deleteSoft": "Delete (Soft)",
      "drawer.deletePerm": "Delete permanently",
      "drawer.history": "Change History",
      "drawer.noHistory": "No history recorded yet.",
      "common.refresh": "Refresh",
      "common.close": "Close",
      "common.cancel": "Cancel",
      "common.open": "Open",
      "common.delete": "Delete",
      "common.noDue": "No due date",
      "common.deleted": "Deleted",
      "common.private": "Private",
      "wh.secretOnce": "Signing secret (shown only once)",
      "toast.sessionExpired": "Your session expired. Sign in again.",
      "empty.col": "No tasks in this column.",
      "empty.list": "No tasks match the current filters.",
      "list.records": "records (X-Total-Count)",
      "toast.moved": "Task #{id} moved to {status}",
      "toast.created": "Created task #{id}",
      "toast.replayed": "Replayed cached response (Idempotency-Key)",
      "toast.updated": "Task #{id} updated (v{v})",
      "toast.restored": "Task #{id} restored",
      "toast.softDeleted": "Task moved to trash (soft delete)",
      "toast.permDeleted": "Task permanently deleted",
      "toast.bulkUpdated": "Updated {n} tasks",
      "toast.bulkDeleted": "Deleted {n} tasks",
      "toast.whAdded": "Webhook subscription added",
      "toast.whDeleted": "Webhook removed",
      "toast.whTested": "Recorded signed HMAC test delivery",
      "toast.curlCopied": "cURL command copied",
      "toast.copyFail": "Clipboard copy unavailable",
      "toast.welcome": "Welcome, {name}",
      "toast.loggedOut": "Signed out",
      "toast.clearDesc": "Description will be cleared (null) on save",
      "toast.clearDue": "Due date will be cleared (null) on save",
      "toast.clearAssignee": "Assignee will be cleared (null) on save",
      "locale": "en-US",
      "page.cursor": "Cursor page {p}{more}",
      "page.more": " · Next available",
      "page.end": " · End",
      "page.offset": "Page {p} of {t} ({total} total)",
      "toast.sameOriginOnly": "For safety, API Explorer only accepts same-origin paths starting with /.",
    },
  };

  function safeStorageGet(key, fallback) {
    try {
      return window.localStorage.getItem(key) || fallback;
    } catch {
      return fallback;
    }
  }

  function safeStorageSet(key, value) {
    try {
      window.localStorage.setItem(key, value);
    } catch {
      // ignore storage quota/privacy mode errors
    }
  }

  const savedTheme = safeStorageGet("vaio-theme", "silver");
  const savedLang = safeStorageGet("vaio-lang", "en");

  const state = {
    lang: savedLang === "bg" ? "bg" : "en",
    theme: ["silver", "champagne", "graphite"].includes(savedTheme) ? savedTheme : "silver",
    view: "board",
    authToken: null, // kept strictly in JS memory (never localStorage)
    authUser: null,
    authMode: "login",
    tasks: [],
    stats: null,
    selectedIds: new Set(),
    pagingMode: "offset",
    offset: 0,
    limit: 10,
    totalCount: 0,
    cursorStack: [null],
    nextCursor: null,
    filters: {
      search: "",
      priority: "",
      tag: "",
      sort: "id",
      order: "asc",
      overdue: false,
      includeDeleted: false,
    },
    editingTask: null,
    clearFlags: { description: false, dueDate: false, assignee: false },
    openApiSpec: null,
    selectedEndpoint: null,
  };

  function t(key, vars = null) {
    const dict = I18N[state.lang] || I18N.en;
    let str = dict[key] ?? I18N.en[key] ?? key;
    if (vars) {
      for (const [k, v] of Object.entries(vars)) {
        str = str.replaceAll(`{${k}}`, String(v));
      }
    }
    return str;
  }

  function applyTheme(theme) {
    state.theme = ["silver", "champagne", "graphite"].includes(theme) ? theme : "silver";
    document.documentElement.setAttribute("data-theme", state.theme);
    safeStorageSet("vaio-theme", state.theme);
    const themeMeta = document.querySelector('meta[name="theme-color"]');
    if (themeMeta) {
      const colors = { silver: "#dde5ee", champagne: "#e7e1d7", graphite: "#273242" };
      themeMeta.setAttribute("content", colors[state.theme] || "#dde5ee");
    }
    document.querySelectorAll("[data-theme-opt]").forEach((btn) => {
      btn.classList.toggle("is-active", btn.dataset.themeOpt === state.theme);
    });
  }

  function applyLanguage(lang) {
    state.lang = lang === "bg" ? "bg" : "en";
    document.documentElement.lang = state.lang;
    safeStorageSet("vaio-lang", state.lang);

    document.querySelectorAll("[data-lang]").forEach((btn) => {
      btn.classList.toggle("is-active", btn.dataset.lang === state.lang);
    });

    document.querySelectorAll("[data-i18n]").forEach((node) => {
      node.textContent = t(node.dataset.i18n);
    });
    document.querySelectorAll("[data-i18n-placeholder]").forEach((node) => {
      node.placeholder = t(node.dataset.i18nPlaceholder);
    });

    // Dynamic labels
    const expStatus = document.getElementById("exp-status");
    if (expStatus && !expStatus.dataset.hasResult) {
      expStatus.textContent = t("exp.noReq");
    }
    const authSubmit = document.getElementById("btn-auth-submit");
    if (authSubmit) {
      authSubmit.textContent = state.authMode === "register" ? t("auth.register") : t("auth.login");
    }
    updateAuthUI();
    updateBulkBar();
    if (state.editingTask) {
      document.getElementById("btn-task-delete").textContent =
        state.editingTask.deletedAt ? t("drawer.deletePerm") : t("drawer.deleteSoft");
    }
    if (state.view === "board") renderBoard();
    if (state.view === "list") renderList();
  }

  function el(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text !== undefined && text !== null) node.textContent = String(text);
    return node;
  }

  function clear(node) {
    while (node.firstChild) node.removeChild(node.firstChild);
  }

  function toast(message, kind = "info") {
    const region = document.getElementById("toast-region");
    const box = el("div", `toast ${kind === "error" ? "toast-error" : kind === "ok" ? "toast-ok" : ""}`, message);
    region.appendChild(box);
    setTimeout(() => box.remove(), 3600);
  }

  function formatDate(iso) {
    if (!iso) return t("common.noDue");
    const d = new Date(iso);
    if (Number.isNaN(d.getTime())) return iso;
    return d.toLocaleDateString(t("locale"), { year: "numeric", month: "short", day: "numeric" });
  }

  function formatDateTime(iso) {
    if (!iso) return "";
    const d = new Date(iso);
    if (Number.isNaN(d.getTime())) return iso;
    return d.toLocaleString(t("locale"), {
      month: "short",
      day: "numeric",
      hour: "2-digit",
      minute: "2-digit",
    });
  }

  function isOverdue(task) {
    return Boolean(task.dueDate && task.status !== "Done" && !task.deletedAt && Date.parse(task.dueDate) < Date.now());
  }

  async function apiFetch(url, options = {}) {
    const headers = { ...(options.headers || {}) };
    if (state.authToken) {
      headers.Authorization = `Bearer ${state.authToken}`;
    }
    // Relative to the page, so the console also works when it is hosted under a sub-path.
    const res = await fetch(url.startsWith("/") ? `.${url}` : url, { ...options, headers });
    const contentType = res.headers.get("content-type") || "";
    // An expired token is dropped, so the next request is an anonymous one.
    if (res.status === 401 && headers.Authorization) {
      state.authToken = null;
      state.authUser = null;
      updateAuthUI();
      toast(t("toast.sessionExpired"), "error");
    }
    let data = null;
    if (res.status !== 204) {
      if (contentType.includes("json")) {
        data = await res.json().catch(() => null);
      } else {
        data = await res.text().catch(() => "");
      }
    }
    return { res, data };
  }

  function extractErrorMessage(data, fallback) {
    if (!data || typeof data !== "object") return fallback;
    if (data.detail) return data.detail;
    if (data.errors) {
      const firstKey = Object.keys(data.errors)[0];
      if (firstKey !== undefined && Array.isArray(data.errors[firstKey])) {
        return data.errors[firstKey][0];
      }
    }
    return data.title || fallback;
  }

  function buildTasksUrl(forBoard = false) {
    const params = new URLSearchParams();
    if (state.filters.search.trim()) params.set("search", state.filters.search.trim());
    if (state.filters.priority) params.set("priority", state.filters.priority);
    if (state.filters.tag.trim()) params.set("tag", state.filters.tag.trim());
    if (state.filters.overdue) params.set("overdue", "true");
    if (state.filters.includeDeleted) params.set("includeDeleted", "true");
    params.set("sort", state.filters.sort);
    params.set("order", state.filters.order);

    if (forBoard) {
      params.set("limit", "100");
      params.set("offset", "0");
    } else if (state.pagingMode === "cursor") {
      params.set("limit", String(state.limit));
      const activeCursor = state.cursorStack[state.cursorStack.length - 1];
      if (activeCursor) params.set("cursor", activeCursor);
    } else {
      params.set("limit", String(state.limit));
      params.set("offset", String(state.offset));
    }
    return `/api/v1/tasks?${params.toString()}`;
  }

  async function refreshAll() {
    await Promise.all([loadStats(), loadTasks()]);
    if (state.view === "webhooks") await Promise.all([loadWebhooks(), loadEvents()]);
    if (state.view === "metrics") await loadMetrics();
  }

  async function loadStats() {
    const { res, data } = await apiFetch("/api/v1/tasks/stats");
    if (!res.ok || !data) return;
    state.stats = data;
    document.getElementById("kpi-total").textContent = String(data.total ?? 0);
    document.getElementById("kpi-todo").textContent = String(data.todo ?? 0);
    document.getElementById("kpi-progress").textContent = String(data.inProgress ?? 0);
    document.getElementById("kpi-done").textContent = String(data.done ?? 0);
    document.getElementById("kpi-overdue").textContent = String(data.overdue ?? 0);
    document.getElementById("kpi-critical").textContent = String(data.byPriority?.critical ?? 0);
  }

  async function loadTasks() {
    const isBoard = state.view === "board";
    const { res, data } = await apiFetch(buildTasksUrl(isBoard));
    if (!res.ok || !Array.isArray(data)) {
      toast(extractErrorMessage(data, "Request failed"), "error");
      return;
    }
    state.tasks = data;
    state.totalCount = Number(res.headers.get("x-total-count") || data.length);
    state.nextCursor = res.headers.get("x-next-cursor") || null;

    if (state.view === "board") renderBoard();
    if (state.view === "list") renderList();
    updateBulkBar();
  }

  function renderBoard() {
    const buckets = { Todo: [], InProgress: [], Done: [] };
    for (const task of state.tasks) {
      if (buckets[task.status]) buckets[task.status].push(task);
    }

    for (const status of ["Todo", "InProgress", "Done"]) {
      const container = document.getElementById(`col-${status}`);
      const countEl = document.getElementById(`count-${status}`);
      clear(container);
      const list = buckets[status];
      countEl.textContent = String(list.length);

      if (list.length === 0) {
        container.appendChild(el("div", "empty-state", t("empty.col")));
        continue;
      }

      for (const task of list) {
        const card = el("article", `task-card ${task.deletedAt ? "is-deleted" : ""}`);
        card.draggable = !task.deletedAt;
        card.dataset.taskId = String(task.id);

        card.addEventListener("dragstart", (ev) => {
          ev.dataTransfer.setData("text/plain", String(task.id));
          ev.dataTransfer.effectAllowed = "move";
        });
        card.addEventListener("click", () => openTaskDrawer(task.id));

        card.appendChild(el("h3", "task-card-title", task.title));
        if (task.description) {
          card.appendChild(el("p", "task-card-desc", task.description));
        }

        const meta = el("div", "task-meta");
        meta.appendChild(el("span", `meta-priority-${task.priority}`, task.priority));
        if (task.tags.length > 0) {
          meta.appendChild(el("span", "", "·"));
          meta.appendChild(el("span", "", task.tags.join(", ")));
        }
        if (task.deletedAt) {
          meta.appendChild(el("span", "", "·"));
          meta.appendChild(el("span", "meta-overdue", t("common.deleted")));
        }
        card.appendChild(meta);

        const foot = el("div", "task-card-foot mono tabular");
        const dueEl = el("span", isOverdue(task) ? "meta-overdue" : "", formatDate(task.dueDate));
        const rightEl = el("span", "", `#${task.id} · v${task.version}`);
        foot.append(dueEl, rightEl);
        card.appendChild(foot);

        container.appendChild(card);
      }
    }
  }

  function renderList() {
    const tbody = document.getElementById("list-tbody");
    clear(tbody);
    document.getElementById("list-meta").textContent = `${state.totalCount} ${t("list.records")}`;

    if (state.tasks.length === 0) {
      const tr = el("tr");
      const td = el("td", "empty-state", t("empty.list"));
      td.colSpan = 9;
      tr.appendChild(td);
      tbody.appendChild(tr);
    } else {
      for (const task of state.tasks) {
        const tr = el("tr");

        const checkTd = el("td");
        const checkbox = document.createElement("input");
        checkbox.type = "checkbox";
        checkbox.checked = state.selectedIds.has(task.id);
        checkbox.disabled = Boolean(task.deletedAt);
        checkbox.addEventListener("change", () => {
          if (checkbox.checked) state.selectedIds.add(task.id);
          else state.selectedIds.delete(task.id);
          updateBulkBar();
        });
        checkTd.appendChild(checkbox);
        tr.appendChild(checkTd);

        tr.appendChild(el("td", "mono tabular", `#${task.id}`));

        const titleTd = el("td");
        const titleBtn = el("button", "row-title-btn", task.title);
        titleBtn.type = "button";
        titleBtn.addEventListener("click", () => openTaskDrawer(task.id));
        titleTd.appendChild(titleBtn);
        if (task.deletedAt) {
          titleTd.appendChild(el("span", "meta-overdue", ` · ${t("common.deleted")}`));
        }
        tr.appendChild(titleTd);

        tr.appendChild(el("td", "mono", task.status));
        tr.appendChild(el("td", `meta-priority-${task.priority}`, task.priority));
        tr.appendChild(el("td", "muted", task.tags.length ? task.tags.join(", ") : "—"));
        tr.appendChild(el("td", isOverdue(task) ? "meta-overdue tabular" : "tabular", formatDate(task.dueDate)));
        tr.appendChild(el("td", "mono muted tabular", `"v${task.version}"`));

        const actTd = el("td", "text-right");
        const openBtn = el("button", "btn btn-surface btn-sm", t("common.open"));
        openBtn.type = "button";
        openBtn.addEventListener("click", () => openTaskDrawer(task.id));
        actTd.appendChild(openBtn);
        tr.appendChild(actTd);

        tbody.appendChild(tr);
      }
    }

    const info = document.getElementById("pagination-info");
    const prevBtn = document.getElementById("btn-page-prev");
    const nextBtn = document.getElementById("btn-page-next");
    if (state.pagingMode === "cursor") {
      info.textContent = t("page.cursor", {
        p: state.cursorStack.length,
        more: state.nextCursor ? t("page.more") : t("page.end"),
      });
      prevBtn.disabled = state.cursorStack.length <= 1;
      nextBtn.disabled = !state.nextCursor;
    } else {
      const pageNum = Math.floor(state.offset / state.limit) + 1;
      const totalPages = Math.max(1, Math.ceil(state.totalCount / state.limit));
      info.textContent = t("page.offset", { p: pageNum, t: totalPages, total: state.totalCount });
      prevBtn.disabled = state.offset <= 0;
      nextBtn.disabled = state.offset + state.limit >= state.totalCount;
    }
  }

  function updateBulkBar() {
    const bar = document.getElementById("bulk-bar");
    const count = state.selectedIds.size;
    bar.classList.toggle("is-hidden", count === 0 || state.view !== "list");
    document.getElementById("bulk-count").textContent = `${t("bulk.selected")} ${count}`;
  }

  function switchView(view) {
    state.view = view;
    document.querySelectorAll(".nav-link").forEach((btn) => {
      btn.classList.toggle("is-active", btn.dataset.view === view);
    });
    document.querySelectorAll(".view").forEach((sec) => {
      sec.classList.toggle("is-active", sec.id === `view-${view}`);
    });
    if (view === "board" || view === "list") {
      loadTasks();
    } else if (view === "explorer") {
      if (!state.openApiSpec) loadOpenApi();
    } else if (view === "webhooks") {
      loadWebhooks();
      loadEvents();
    } else if (view === "metrics") {
      loadMetrics();
    }
    updateBulkBar();
  }

  function setupDragAndDrop() {
    document.querySelectorAll(".kanban-list").forEach((col) => {
      col.addEventListener("dragover", (ev) => {
        ev.preventDefault();
        col.classList.add("is-drag-over");
      });
      col.addEventListener("dragleave", () => col.classList.remove("is-drag-over"));
      col.addEventListener("drop", async (ev) => {
        ev.preventDefault();
        col.classList.remove("is-drag-over");
        const id = Number(ev.dataTransfer.getData("text/plain"));
        const targetStatus = col.dataset.dropStatus;
        const task = state.tasks.find((t) => t.id === id);
        if (!task || !targetStatus || task.status === targetStatus) return;

        const { res, data } = await apiFetch(`/api/v1/tasks/${id}`, {
          method: "PATCH",
          headers: {
            "Content-Type": "application/merge-patch+json",
            "If-Match": `"v${task.version}"`,
          },
          body: JSON.stringify({ status: targetStatus }),
        });

        if (!res.ok) {
          toast(extractErrorMessage(data, "Update failed"), "error");
          return;
        }
        toast(t("toast.moved", { id, status: targetStatus }), "ok");
        await refreshAll();
      });
    });
  }

  async function openTaskDrawer(id) {
    const { res, data } = await apiFetch(`/api/v1/tasks/${id}?includeDeleted=true`);
    if (!res.ok || !data) {
      toast(extractErrorMessage(data, "Not found"), "error");
      return;
    }

    state.editingTask = data;
    state.clearFlags = { description: false, dueDate: false, assignee: false };

    document.getElementById("drawer-title").textContent = `#${data.id} · ${data.title}`;
    document.getElementById("drawer-meta").textContent =
      [`ETag: "v${data.version}"`, data.ownerId ? t("common.private") : "", data.deletedAt ? t("common.deleted") : ""].filter(Boolean).join(" · ");
    document.getElementById("edit-title").value = data.title;
    document.getElementById("edit-desc").value = data.description || "";
    document.getElementById("edit-status").value = data.status;
    document.getElementById("edit-priority").value = data.priority;
    document.getElementById("edit-due").value = data.dueDate ? data.dueDate.slice(0, 10) : "";
    document.getElementById("edit-assignee").value = data.assignee || "";
    document.getElementById("edit-tags").value = (data.tags || []).join(", ");

    const restoreBtn = document.getElementById("btn-task-restore");
    const deleteBtn = document.getElementById("btn-task-delete");
    restoreBtn.classList.toggle("is-hidden", !data.deletedAt);
    deleteBtn.textContent = data.deletedAt ? t("drawer.deletePerm") : t("drawer.deleteSoft");

    document.getElementById("drawer-backdrop").classList.remove("is-hidden");
    await loadTaskHistory(id);
  }

  async function loadTaskHistory(id) {
    const box = document.getElementById("drawer-history");
    clear(box);
    const { res, data } = await apiFetch(`/api/v1/tasks/${id}/history`);
    if (!res.ok || !Array.isArray(data) || data.length === 0) {
      box.appendChild(el("div", "muted", t("drawer.noHistory")));
      return;
    }

    for (const ev of data) {
      const row = el("div", "stack-row");
      const top = el("div", "stack-row-top");
      top.appendChild(el("strong", "", [ev.action, ev.actorName].filter(Boolean).join(" · ")));
      top.appendChild(el("span", "muted mono tabular", formatDateTime(ev.timestamp)));
      row.appendChild(top);
      if (Array.isArray(ev.changes) && ev.changes.length > 0) {
        const summary = ev.changes.map((c) => `${c.field}: ${JSON.stringify(c.from)} → ${JSON.stringify(c.to)}`).join(" | ");
        row.appendChild(el("span", "muted mono", summary));
      }
      box.appendChild(row);
    }
  }

  const SAMPLE_BODIES = {
    "POST /api/v1/tasks": {
      title: "Verify optimistic concurrency",
      description: "Test ETag and If-Match in the API Explorer.",
      priority: "High",
      tags: ["api", "qa"],
      dueDate: new Date(Date.now() + 3 * 86400_000).toISOString(),
    },
    "PUT /api/v1/tasks/{id}": {
      title: "Replaced task (PUT)",
      description: "Full entity replacement",
      status: "InProgress",
      priority: "Medium",
      tags: ["updated"],
      dueDate: null,
    },
    "PATCH /api/v1/tasks/{id}": {
      status: "Done",
      dueDate: null,
    },
    "PATCH /api/v1/tasks/bulk": {
      ids: [1, 2],
      priority: "High",
      addTags: ["sprint-1"],
    },
    "DELETE /api/v1/tasks/bulk": {
      ids: [6],
      permanent: false,
    },
    "POST /api/v1/auth/register": {
      email: "dev@example.com",
      displayName: "Developer",
      password: "StrongPassword123",
    },
    "POST /api/v1/auth/login": {
      email: "dev@example.com",
      password: "StrongPassword123",
    },
    "POST /api/v1/webhooks": {
      name: "Audit Endpoint",
      url: "https://httpbin.org/post",
      events: ["task.created", "task.completed"],
    },
  };

  async function loadOpenApi() {
    const { res, data } = await apiFetch("/openapi/v1.json");
    if (!res.ok || !data) return;
    state.openApiSpec = data;
    const list = document.getElementById("explorer-endpoints");
    clear(list);

    const methods = ["get", "post", "put", "patch", "delete"];
    const endpoints = [];
    for (const [pathKey, ops] of Object.entries(data.paths || {})) {
      for (const method of methods) {
        if (ops[method]) {
          endpoints.push({ method: method.toUpperCase(), path: pathKey, summary: ops[method].summary || "" });
        }
      }
    }
    document.getElementById("explorer-count").textContent = String(endpoints.length);

    for (const ep of endpoints) {
      const btn = el("button", "endpoint-item");
      btn.type = "button";
      btn.appendChild(el("span", `method-label m-${ep.method}`, ep.method));
      btn.appendChild(el("code", "mono", ep.path));
      btn.addEventListener("click", () => selectEndpoint(ep, btn));
      list.appendChild(btn);
    }

    if (endpoints.length > 0) {
      selectEndpoint(endpoints[0], list.firstChild);
    }
  }

  function selectEndpoint(ep, btn) {
    state.selectedEndpoint = ep;
    document.querySelectorAll(".endpoint-item").forEach((b) => b.classList.remove("is-active"));
    if (btn) btn.classList.add("is-active");

    const methodEl = document.getElementById("exp-method");
    methodEl.textContent = ep.method;
    methodEl.className = `method-label m-${ep.method}`;
    document.getElementById("exp-path").textContent = ep.path;
    document.getElementById("exp-summary").textContent = ep.summary;

    const urlVal = ep.path.includes("{id}") ? ep.path.replace("{id}", "1") : ep.path;
    document.getElementById("exp-url").value = urlVal;

    const hasBody = ep.method === "POST" || ep.method === "PUT" || ep.method === "PATCH" || ep.path.endsWith("/bulk");
    document.getElementById("exp-body-wrap").classList.toggle("is-hidden", !hasBody);
    const key = `${ep.method} ${ep.path}`;
    document.getElementById("exp-body").value = SAMPLE_BODIES[key] ? JSON.stringify(SAMPLE_BODIES[key], null, 2) : "{}";
    updateCurlPreview();
  }

  function updateCurlPreview() {
    const ep = state.selectedEndpoint;
    if (!ep) return;
    const rawUrl = document.getElementById("exp-url").value.trim() || ep.path;
    const safeUrl = rawUrl.startsWith("/") && !rawUrl.startsWith("//") ? rawUrl : ep.path;
    const fullUrl = new URL(`.${safeUrl}`, document.baseURI).href;
    const lines = [`curl -i -X ${ep.method} "${fullUrl}"`];
    if (state.authToken) lines.push(`  -H "Authorization: Bearer <token>"`);

    const idem = document.getElementById("exp-idempotency").value.trim();
    const ifMatch = document.getElementById("exp-if-match").value.trim();
    const corr = document.getElementById("exp-correlation").value.trim();
    if (idem) lines.push(`  -H "Idempotency-Key: ${idem.replaceAll('"', '\\"')}"`);
    if (ifMatch) lines.push(`  -H 'If-Match: ${ifMatch.replaceAll("'", "'\\''")}'`);
    if (corr) lines.push(`  -H "X-Correlation-Id: ${corr.replaceAll('"', '\\"')}"`);

    const bodyWrapHidden = document.getElementById("exp-body-wrap").classList.contains("is-hidden");
    if (!bodyWrapHidden) {
      const bodyText = document.getElementById("exp-body").value.trim();
      const ct = ep.method === "PATCH" ? "application/merge-patch+json" : "application/json";
      lines.push(`  -H "Content-Type: ${ct}"`);
      lines.push(`  -d '${bodyText.replaceAll("'", "'\\''")}'`);
    }
    document.getElementById("exp-curl").textContent = lines.join(" \\\n");
  }

  async function executeExplorerRequest() {
    const ep = state.selectedEndpoint;
    if (!ep) return;
    const url = document.getElementById("exp-url").value.trim();
    if (!url.startsWith("/") || url.startsWith("//")) {
      toast(t("toast.sameOriginOnly"), "error");
      return;
    }
    const headers = {};
    const idem = document.getElementById("exp-idempotency").value.trim();
    const ifMatch = document.getElementById("exp-if-match").value.trim();
    const corr = document.getElementById("exp-correlation").value.trim();
    if (idem) headers["Idempotency-Key"] = idem;
    if (ifMatch) headers["If-Match"] = ifMatch;
    if (corr) headers["X-Correlation-Id"] = corr;

    const options = { method: ep.method, headers };
    const bodyWrapHidden = document.getElementById("exp-body-wrap").classList.contains("is-hidden");
    if (!bodyWrapHidden) {
      headers["Content-Type"] = ep.method === "PATCH" ? "application/merge-patch+json" : "application/json";
      options.body = document.getElementById("exp-body").value;
    }

    const started = performance.now();
    const { res, data } = await apiFetch(url, options);
    const ms = (performance.now() - started).toFixed(1);

    const statusEl = document.getElementById("exp-status");
    statusEl.dataset.hasResult = "1";
    statusEl.textContent = `HTTP ${res.status} ${res.statusText}`;
    statusEl.className = `mono ${res.ok ? "m-GET" : "m-DELETE"}`;
    document.getElementById("exp-duration").textContent = `${ms} ms`;

    const interestingHeaders = [
      "etag",
      "location",
      "content-type",
      "x-total-count",
      "x-next-cursor",
      "x-correlation-id",
      "x-ratelimit-remaining",
      "x-idempotency-replayed",
      "retry-after",
    ];
    const headerLines = [];
    for (const h of interestingHeaders) {
      const val = res.headers.get(h);
      if (val) headerLines.push(`${h}: ${val}`);
    }
    document.getElementById("exp-headers").textContent = headerLines.join("\n") || t("exp.noHeaders");
    document.getElementById("exp-response").textContent =
      data === null || data === "" ? t("exp.emptyBody") : typeof data === "string" ? data : JSON.stringify(data, null, 2);

    if (res.ok && ep.method !== "GET") {
      await refreshAll();
    }
  }

  async function loadWebhooks() {
    const [hooksRes, delRes] = await Promise.all([
      apiFetch("/api/v1/webhooks"),
      apiFetch("/api/v1/webhooks/deliveries?limit=25"),
    ]);

    const hookBox = document.getElementById("webhook-list");
    clear(hookBox);
    if (Array.isArray(hooksRes.data) && hooksRes.data.length > 0) {
      for (const hook of hooksRes.data) {
        const row = el("div", "stack-row");
        const top = el("div", "stack-row-top");
        top.appendChild(el("strong", "", hook.name));
        const actions = el("div", "stack-row-actions");
        const testBtn = el("button", "btn btn-surface btn-sm", t("wh.testSim"));
        testBtn.type = "button";
        testBtn.addEventListener("click", async () => {
          const { res } = await apiFetch(`/api/v1/webhooks/${encodeURIComponent(hook.id)}/test`, { method: "POST" });
          if (res.ok) {
            toast(t("toast.whTested"), "ok");
            loadWebhooks();
          }
        });
        const delBtn = el("button", "btn btn-danger btn-sm", t("common.delete"));
        delBtn.type = "button";
        delBtn.addEventListener("click", async () => {
          const { res } = await apiFetch(`/api/v1/webhooks/${encodeURIComponent(hook.id)}`, { method: "DELETE" });
          if (res.ok) {
            toast(t("toast.whDeleted"), "ok");
            loadWebhooks();
          }
        });
        actions.append(testBtn, delBtn);
        top.appendChild(actions);
        row.appendChild(top);
        row.appendChild(el("span", "muted mono", hook.url));
        row.appendChild(el("span", "muted", `${hook.events.join(", ")} · ${hook.secretHint}`));
        hookBox.appendChild(row);
      }
    } else {
      hookBox.appendChild(el("div", "muted", t("wh.emptyHooks")));
    }

    const delBox = document.getElementById("delivery-list");
    clear(delBox);
    if (Array.isArray(delRes.data) && delRes.data.length > 0) {
      for (const d of delRes.data) {
        const row = el("div", "stack-row");
        const top = el("div", "stack-row-top");
        top.appendChild(el("strong", "", `${d.event} · ${d.webhookName}`));
        top.appendChild(el("span", "muted mono tabular", `${d.status} · HTTP ${d.statusCode ?? "—"} · ${d.durationMs}ms`));
        row.appendChild(top);
        row.appendChild(el("span", "muted mono", `HMAC: ${d.signature.slice(0, 32)}…`));
        row.appendChild(el("span", "muted mono tabular", formatDateTime(d.timestamp)));
        delBox.appendChild(row);
      }
    } else {
      delBox.appendChild(el("div", "muted", t("wh.emptyDeliveries")));
    }
  }

  async function loadEvents() {
    const { res, data } = await apiFetch("/api/v1/events?limit=25");
    const box = document.getElementById("events-list");
    clear(box);
    if (!res.ok || !Array.isArray(data) || data.length === 0) {
      box.appendChild(el("div", "muted", t("events.empty")));
      return;
    }

    for (const ev of data) {
      const row = el("div", "stack-row");
      const top = el("div", "stack-row-top");
      top.appendChild(el("strong", "", `#${ev.taskId} ${ev.taskTitle ?? ""}`));
      top.appendChild(el("span", "muted mono tabular", [ev.action, ev.actorName, formatDateTime(ev.timestamp)].filter(Boolean).join(" · ")));
      row.appendChild(top);
      if (Array.isArray(ev.changes) && ev.changes.length > 0) {
        row.appendChild(
          el("span", "muted mono", ev.changes.map((c) => `${c.field}: ${JSON.stringify(c.from)} → ${JSON.stringify(c.to)}`).join(" | ")),
        );
      }
      box.appendChild(row);
    }
  }

  async function loadMetrics() {
    const [sumRes, liveRes, readyRes, promRes] = await Promise.all([
      apiFetch("/api/v1/metrics/summary"),
      apiFetch("/health/live"),
      apiFetch("/health/ready"),
      apiFetch("/metrics"),
    ]);

    if (sumRes.res.ok && sumRes.data) {
      const s = sumRes.data;
      document.getElementById("m-requests").textContent = String(s.totalRequests);
      document.getElementById("m-avg").textContent = `${s.latencyMs.avg} ms`;
      document.getElementById("m-p95").textContent = `${s.latencyMs.p95} ms`;
      document.getElementById("m-429").textContent = String(s.totalRateLimited);

      const bars = document.getElementById("status-bars");
      clear(bars);
      const entries = Object.entries(s.byStatus || {});
      const maxVal = Math.max(1, ...entries.map(([, v]) => Number(v)));
      for (const [cls, count] of entries) {
        const row = el("div", "bar-row");
        row.appendChild(el("span", "mono", cls));
        const track = el("div", "bar-track");
        const fill = el("div", "bar-fill");
        fill.style.width = `${Math.round((Number(count) / maxVal) * 100)}%`;
        track.appendChild(fill);
        row.appendChild(track);
        row.appendChild(el("span", "mono tabular text-right", String(count)));
        bars.appendChild(row);
      }

      const tbody = document.getElementById("logs-tbody");
      clear(tbody);
      for (const log of s.recentLogs || []) {
        const tr = el("tr");
        tr.appendChild(el("td", "mono muted tabular", formatDateTime(log.timestamp)));
        tr.appendChild(el("td", `method-label m-${log.method}`, log.method));
        tr.appendChild(el("td", "mono", log.path));
        tr.appendChild(el("td", `mono tabular ${log.status >= 400 ? "m-DELETE" : "m-GET"}`, String(log.status)));
        tr.appendChild(el("td", "mono tabular text-right", String(log.durationMs)));
        tr.appendChild(el("td", "mono muted", log.correlationId.slice(0, 22)));
        tbody.appendChild(tr);
      }
    }

    const healthGrid = document.getElementById("health-grid");
    clear(healthGrid);
    const liveItem = el("div", "health-item");
    liveItem.appendChild(el("span", "kpi-label", "Liveness (/health/live)"));
    liveItem.appendChild(el("span", "health-val", liveRes.res.ok ? "Healthy" : "Down"));
    const readyItem = el("div", "health-item");
    readyItem.appendChild(el("span", "kpi-label", "Readiness (/health/ready)"));
    readyItem.appendChild(
      el("span", "health-val", readyRes.res.ok ? `Ready (${readyRes.data?.storage || "ok"})` : "Unavailable"),
    );
    healthGrid.append(liveItem, readyItem);

    if (typeof promRes.data === "string") {
      document.getElementById("prom-output").textContent = promRes.data;
    }
  }

  function updateAuthUI() {
    const btn = document.getElementById("btn-auth");
    const signedIn = document.getElementById("auth-signed-in");
    const signedOut = document.getElementById("auth-signed-out");
    if (state.authUser) {
      btn.textContent = state.authUser.displayName;
      signedIn.hidden = false;
      signedOut.hidden = true;
      document.getElementById("auth-user-name").textContent = state.authUser.displayName;
      document.getElementById("auth-user-email").textContent = state.authUser.email;
      document.getElementById("auth-user-role").textContent = state.authUser.role;
    } else {
      btn.textContent = t("auth.button");
      signedIn.hidden = true;
      signedOut.hidden = false;
    }
  }

  function exportTasks(format) {
    if (format === "json") {
      downloadText("tasks.json", JSON.stringify(state.tasks, null, 2), "application/json");
      return;
    }
    const header = ["id", "title", "status", "priority", "tags", "dueDate", "assignee", "version"];
    const rows = state.tasks.map((task) =>
      header.map((k) => {
        const raw = k === "tags" ? (task.tags || []).join("|") : (task[k] ?? "");
        const str = String(raw);
        const safe = /^[=+\-@\t\r]/.test(str) ? `'${str}` : str;
        return `"${safe.replaceAll('"', '""')}"`;
      }).join(","),
    );
    downloadText("tasks.csv", [header.join(","), ...rows].join("\n"), "text/csv");
  }

  function downloadText(filename, content, mime) {
    const blob = new Blob([content], { type: mime });
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = filename;
    document.body.appendChild(a);
    a.click();
    a.remove();
    URL.revokeObjectURL(url);
  }

  function closeAllOverlays() {
    document.getElementById("modal-create").classList.add("is-hidden");
    document.getElementById("modal-auth").classList.add("is-hidden");
    document.getElementById("drawer-backdrop").classList.add("is-hidden");
    state.editingTask = null;
  }

  function bindEvents() {
    document.querySelectorAll("[data-view]").forEach((btn) => {
      btn.addEventListener("click", () => switchView(btn.dataset.view));
    });
    document.querySelectorAll("[data-view-link]").forEach((a) => {
      a.addEventListener("click", (ev) => {
        ev.preventDefault();
        switchView(a.dataset.viewLink);
      });
    });
    document.querySelectorAll("[data-jump-view]").forEach((btn) => {
      btn.addEventListener("click", () => switchView(btn.dataset.jumpView));
    });

    // Language switch (BG / EN)
    document.querySelectorAll("[data-lang]").forEach((btn) => {
      btn.addEventListener("click", () => applyLanguage(btn.dataset.lang));
    });

    // Theme switch (Silver / Champagne / Graphite Dusk)
    document.querySelectorAll("[data-theme-opt]").forEach((btn) => {
      btn.addEventListener("click", () => applyTheme(btn.dataset.themeOpt));
    });

    document.getElementById("btn-new-task").addEventListener("click", () => {
      document.getElementById("modal-create").classList.remove("is-hidden");
      document.getElementById("create-title").focus();
    });

    document.getElementById("btn-auth").addEventListener("click", () => {
      updateAuthUI();
      document.getElementById("modal-auth").classList.remove("is-hidden");
    });

    document.querySelectorAll("[data-close-modal]").forEach((btn) => {
      btn.addEventListener("click", () => {
        document.getElementById(btn.dataset.closeModal).classList.add("is-hidden");
      });
    });

    // Close modals/drawer on backdrop click or Escape key
    document.querySelectorAll(".modal-backdrop, .drawer-backdrop").forEach((backdrop) => {
      backdrop.addEventListener("click", (ev) => {
        if (ev.target === backdrop) closeAllOverlays();
      });
    });
    document.addEventListener("keydown", (ev) => {
      if (ev.key === "Escape") closeAllOverlays();
    });

    document.getElementById("btn-close-drawer").addEventListener("click", () => {
      document.getElementById("drawer-backdrop").classList.add("is-hidden");
      state.editingTask = null;
    });

    let searchTimer = null;
    document.getElementById("filter-search").addEventListener("input", (ev) => {
      clearTimeout(searchTimer);
      searchTimer = setTimeout(() => {
        state.filters.search = ev.target.value;
        state.offset = 0;
        state.cursorStack = [null];
        loadTasks();
      }, 180);
    });
    document.getElementById("filter-priority").addEventListener("change", (ev) => {
      state.filters.priority = ev.target.value;
      state.offset = 0;
      state.cursorStack = [null];
      loadTasks();
    });
    document.getElementById("filter-tag").addEventListener("input", (ev) => {
      clearTimeout(searchTimer);
      searchTimer = setTimeout(() => {
        state.filters.tag = ev.target.value;
        state.offset = 0;
        state.cursorStack = [null];
        loadTasks();
      }, 180);
    });
    document.getElementById("filter-sort").addEventListener("change", (ev) => {
      const [sort, order] = ev.target.value.split(":");
      state.filters.sort = sort;
      state.filters.order = order;
      state.offset = 0;
      state.cursorStack = [null];
      loadTasks();
    });
    document.getElementById("toggle-overdue").addEventListener("click", (ev) => {
      state.filters.overdue = !state.filters.overdue;
      ev.currentTarget.classList.toggle("is-active", state.filters.overdue);
      ev.currentTarget.setAttribute("aria-pressed", String(state.filters.overdue));
      loadTasks();
    });
    document.getElementById("toggle-deleted").addEventListener("click", (ev) => {
      state.filters.includeDeleted = !state.filters.includeDeleted;
      ev.currentTarget.classList.toggle("is-active", state.filters.includeDeleted);
      ev.currentTarget.setAttribute("aria-pressed", String(state.filters.includeDeleted));
      loadTasks();
    });

    document.querySelectorAll("[data-paging-mode]").forEach((btn) => {
      btn.addEventListener("click", () => {
        state.pagingMode = btn.dataset.pagingMode;
        state.offset = 0;
        state.cursorStack = [null];
        document.querySelectorAll("[data-paging-mode]").forEach((b) => b.classList.toggle("is-active", b === btn));
        loadTasks();
      });
    });
    document.getElementById("page-limit").addEventListener("change", (ev) => {
      state.limit = Number(ev.target.value) || 10;
      state.offset = 0;
      state.cursorStack = [null];
      loadTasks();
    });
    document.getElementById("btn-page-prev").addEventListener("click", () => {
      if (state.pagingMode === "cursor") {
        if (state.cursorStack.length > 1) state.cursorStack.pop();
      } else {
        state.offset = Math.max(0, state.offset - state.limit);
      }
      loadTasks();
    });
    document.getElementById("btn-page-next").addEventListener("click", () => {
      if (state.pagingMode === "cursor") {
        if (state.nextCursor) state.cursorStack.push(state.nextCursor);
      } else if (state.offset + state.limit < state.totalCount) {
        state.offset += state.limit;
      }
      loadTasks();
    });
    document.getElementById("btn-export-csv").addEventListener("click", () => exportTasks("csv"));
    document.getElementById("btn-export-json").addEventListener("click", () => exportTasks("json"));

    document.getElementById("check-all").addEventListener("change", (ev) => {
      state.selectedIds.clear();
      if (ev.target.checked) {
        for (const task of state.tasks) {
          if (!task.deletedAt) state.selectedIds.add(task.id);
        }
      }
      renderList();
      updateBulkBar();
    });

    document.getElementById("btn-bulk-clear").addEventListener("click", () => {
      state.selectedIds.clear();
      document.getElementById("check-all").checked = false;
      renderList();
      updateBulkBar();
    });
    document.getElementById("btn-bulk-apply").addEventListener("click", async () => {
      const payload = { ids: Array.from(state.selectedIds) };
      const st = document.getElementById("bulk-status").value;
      const pr = document.getElementById("bulk-priority").value;
      const tag = document.getElementById("bulk-tag").value.trim();
      if (st) payload.status = st;
      if (pr) payload.priority = pr;
      if (tag) payload.addTags = [tag];
      const { res, data } = await apiFetch("/api/v1/tasks/bulk", {
        method: "PATCH",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(payload),
      });
      if (!res.ok) {
        toast(extractErrorMessage(data, "Bulk update failed"), "error");
        return;
      }
      toast(t("toast.bulkUpdated", { n: data.updatedCount }), "ok");
      state.selectedIds.clear();
      document.getElementById("bulk-tag").value = "";
      await refreshAll();
    });
    document.getElementById("btn-bulk-delete").addEventListener("click", async () => {
      const { res, data } = await apiFetch("/api/v1/tasks/bulk", {
        method: "DELETE",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ ids: Array.from(state.selectedIds), permanent: false }),
      });
      if (!res.ok) {
        toast(extractErrorMessage(data, "Bulk delete failed"), "error");
        return;
      }
      toast(t("toast.bulkDeleted", { n: data.deletedCount }), "ok");
      state.selectedIds.clear();
      await refreshAll();
    });

    document.getElementById("create-task-form").addEventListener("submit", async (ev) => {
      ev.preventDefault();
      const rawTags = document.getElementById("create-tags").value;
      const tags = rawTags ? rawTags.split(",").map((s) => s.trim()).filter(Boolean) : [];
      const dueVal = document.getElementById("create-due").value;
      const body = {
        title: document.getElementById("create-title").value.trim(),
        description: document.getElementById("create-desc").value.trim() || null,
        priority: document.getElementById("create-priority").value,
        dueDate: dueVal ? `${dueVal}T12:00:00Z` : null,
        tags,
        assignee: document.getElementById("create-assignee").value.trim() || null,
      };
      const headers = { "Content-Type": "application/json" };
      const idem = document.getElementById("create-idempotency").value.trim();
      if (idem) headers["Idempotency-Key"] = idem;

      const { res, data } = await apiFetch("/api/v1/tasks", {
        method: "POST",
        headers,
        body: JSON.stringify(body),
      });
      if (!res.ok) {
        toast(extractErrorMessage(data, "Invalid task data"), "error");
        return;
      }
      const replayed = res.headers.get("x-idempotency-replayed") === "true";
      toast(replayed ? t("toast.replayed") : t("toast.created", { id: data.id }), "ok");
      ev.target.reset();
      document.getElementById("modal-create").classList.add("is-hidden");
      await refreshAll();
    });

    document.getElementById("btn-clear-desc").addEventListener("click", () => {
      document.getElementById("edit-desc").value = "";
      state.clearFlags.description = true;
      toast(t("toast.clearDesc"));
    });
    document.getElementById("btn-clear-due").addEventListener("click", () => {
      document.getElementById("edit-due").value = "";
      state.clearFlags.dueDate = true;
      toast(t("toast.clearDue"));
    });
    document.getElementById("btn-clear-assignee").addEventListener("click", () => {
      document.getElementById("edit-assignee").value = "";
      state.clearFlags.assignee = true;
      toast(t("toast.clearAssignee"));
    });

    document.getElementById("edit-task-form").addEventListener("submit", async (ev) => {
      ev.preventDefault();
      if (!state.editingTask) return;
      const task = state.editingTask;
      const dueVal = document.getElementById("edit-due").value;
      const descVal = document.getElementById("edit-desc").value.trim();
      const assigneeVal = document.getElementById("edit-assignee").value.trim();
      const tags = document.getElementById("edit-tags").value.split(",").map((s) => s.trim()).filter(Boolean);

      const patch = {
        title: document.getElementById("edit-title").value.trim(),
        status: document.getElementById("edit-status").value,
        priority: document.getElementById("edit-priority").value,
        tags,
        description: state.clearFlags.description || !descVal ? null : descVal,
        dueDate: state.clearFlags.dueDate || !dueVal ? null : `${dueVal}T12:00:00Z`,
        assignee: state.clearFlags.assignee || !assigneeVal ? null : assigneeVal,
      };

      const { res, data } = await apiFetch(`/api/v1/tasks/${task.id}`, {
        method: "PATCH",
        headers: {
          "Content-Type": "application/merge-patch+json",
          "If-Match": `"v${task.version}"`,
        },
        body: JSON.stringify(patch),
      });

      if (!res.ok) {
        toast(extractErrorMessage(data, "Save failed"), "error");
        return;
      }
      toast(t("toast.updated", { id: task.id, v: data.version }), "ok");
      state.editingTask = data;
      document.getElementById("drawer-meta").textContent = [`ETag: "v${data.version}"`, data.ownerId ? t("common.private") : ""].filter(Boolean).join(" · ");
      state.clearFlags = { description: false, dueDate: false, assignee: false };
      await refreshAll();
      await loadTaskHistory(task.id);
    });

    document.getElementById("btn-test-stale").addEventListener("click", async () => {
      if (!state.editingTask) return;
      const { res, data } = await apiFetch(`/api/v1/tasks/${state.editingTask.id}`, {
        method: "PATCH",
        headers: {
          "Content-Type": "application/merge-patch+json",
          "If-Match": '"v0"',
        },
        body: JSON.stringify({ title: "Stale write test" }),
      });
      toast(`HTTP ${res.status}: ${extractErrorMessage(data, "ETag conflict")}`, res.status === 412 ? "ok" : "error");
    });

    document.getElementById("btn-task-restore").addEventListener("click", async () => {
      if (!state.editingTask) return;
      const { res, data } = await apiFetch(`/api/v1/tasks/${state.editingTask.id}/restore`, { method: "POST" });
      if (!res.ok) {
        toast(extractErrorMessage(data, "Restore failed"), "error");
        return;
      }
      toast(t("toast.restored", { id: data.id }), "ok");
      await refreshAll();
      await openTaskDrawer(data.id);
    });

    document.getElementById("btn-task-delete").addEventListener("click", async () => {
      if (!state.editingTask) return;
      const perm = Boolean(state.editingTask.deletedAt);
      const { res, data } = await apiFetch(
        `/api/v1/tasks/${state.editingTask.id}${perm ? "?permanent=true" : ""}`,
        { method: "DELETE" },
      );
      if (!res.ok) {
        toast(extractErrorMessage(data, "Delete failed"), "error");
        return;
      }
      toast(perm ? t("toast.permDeleted") : t("toast.softDeleted"), "ok");
      document.getElementById("drawer-backdrop").classList.add("is-hidden");
      state.editingTask = null;
      await refreshAll();
    });

    document.querySelectorAll("[data-auth-mode]").forEach((tab) => {
      tab.addEventListener("click", () => {
        state.authMode = tab.dataset.authMode;
        document.querySelectorAll("[data-auth-mode]").forEach((tb) => tb.classList.toggle("is-active", tb === tab));
        const isRegister = state.authMode === "register";
        document.getElementById("auth-name-wrap").hidden = !isRegister;
        document.getElementById("auth-name").required = isRegister;
        document.getElementById("btn-auth-submit").textContent =
          isRegister ? t("auth.register") : t("auth.login");
      });
    });

    document.getElementById("auth-form").addEventListener("submit", async (ev) => {
      ev.preventDefault();
      const email = document.getElementById("auth-email").value.trim();
      const password = document.getElementById("auth-password").value;
      const displayName = document.getElementById("auth-name").value.trim();
      const url = state.authMode === "register" ? "/api/v1/auth/register" : "/api/v1/auth/login";
      const body = state.authMode === "register" ? { email, displayName, password } : { email, password };

      const { res, data } = await apiFetch(url, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
      });
      if (!res.ok) {
        toast(extractErrorMessage(data, "Authentication failed"), "error");
        return;
      }
      state.authToken = data.token;
      state.authUser = data.user;
      updateAuthUI();
      document.getElementById("modal-auth").classList.add("is-hidden");
      ev.target.reset();
      toast(t("toast.welcome", { name: data.user.displayName }), "ok");
      await refreshAll();
    });

    document.getElementById("btn-logout").addEventListener("click", async () => {
      await apiFetch("/api/v1/auth/logout", { method: "POST" });
      document.getElementById("wh-secret").textContent = "";
      document.getElementById("wh-secret").hidden = true;
      state.authToken = null;
      state.authUser = null;
      updateAuthUI();
      document.getElementById("modal-auth").classList.add("is-hidden");
      toast(t("toast.loggedOut"));
      await refreshAll();
    });

    ["exp-url", "exp-idempotency", "exp-if-match", "exp-correlation", "exp-body"].forEach((id) => {
      document.getElementById(id).addEventListener("input", updateCurlPreview);
    });
    document.getElementById("btn-exp-send").addEventListener("click", executeExplorerRequest);
    document.getElementById("btn-copy-curl").addEventListener("click", async () => {
      try {
        await navigator.clipboard.writeText(document.getElementById("exp-curl").textContent);
        toast(t("toast.curlCopied"), "ok");
      } catch {
        toast(t("toast.copyFail"), "error");
      }
    });

    document.getElementById("webhook-form").addEventListener("submit", async (ev) => {
      ev.preventDefault();
      const events = Array.from(document.querySelectorAll("#wh-events input:checked")).map((i) => i.value);
      const body = {
        name: document.getElementById("wh-name").value.trim(),
        url: document.getElementById("wh-url").value.trim(),
        events,
      };
      const { res, data } = await apiFetch("/api/v1/webhooks", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
      });
      if (!res.ok) {
        toast(extractErrorMessage(data, "Webhook error"), "error");
        return;
      }
      toast(t("toast.whAdded"), "ok");
      ev.target.reset();
      // Set as text only, and cleared on sign-out.
      const secretBox = document.getElementById("wh-secret");
      secretBox.textContent = data.secret ? `${t("wh.secretOnce")}: ${data.secret}` : "";
      secretBox.hidden = !data.secret;
      loadWebhooks();
    });
    document.getElementById("btn-refresh-hooks").addEventListener("click", loadWebhooks);
    document.getElementById("btn-refresh-events").addEventListener("click", loadEvents);
    document.getElementById("btn-refresh-metrics").addEventListener("click", loadMetrics);
  }

  document.addEventListener("DOMContentLoaded", () => {
    applyTheme(state.theme);
    bindEvents();
    setupDragAndDrop();
    applyLanguage(state.lang);
    refreshAll();
  });
})();
