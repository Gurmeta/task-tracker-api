// Landing page of the project site: a cross-media menu over slowly moving light waves.
(() => {
  "use strict";

  const REPO = "https://github.com/Gurmeta/task-tracker-api";

  // Icons are original line drawings on a 24 x 24 grid.
  const SECTIONS = [
    {
      name: "Overview",
      icon: "M3 11l9-7 9 7M6 10v10h12V10",
      items: [
        {
          title: "What it is",
          text: "A task management REST API built with ASP.NET Core Minimal API, with a web console served by the same process. A portfolio project, built and delivered the way a real service would be.",
          image: ["img/console.jpg", "The web console with the task board"],
          link: ["demo/", "Try it in your browser"],
        },
        {
          title: "Live demo",
          text: "The full console on sample data. It runs entirely in your browser, so nothing you type leaves it, and a reload starts over.",
          link: ["demo/", "Open the demo"],
        },
        {
          title: "Source code",
          text: "C# and .NET 10, with integration tests that run against the real API and a temporary database per test.",
          link: [REPO, "Open the repository on GitHub"],
        },
      ],
    },
    {
      name: "Features",
      icon: "M12 3l2.6 5.6 6.1.7-4.5 4.2 1.2 6-5.4-3-5.4 3 1.2-6-4.5-4.2 6.1-.7z",
      items: [
        {
          title: "No lost updates",
          text: "Every task has a version. A change with an outdated If-Match is refused with 412 instead of overwriting someone else's work.",
          code: 'PATCH /api/v1/tasks/1\nIf-Match: "v1"\n\n{ "status": "Done" }',
        },
        {
          title: "Safe retries",
          text: "A repeated POST with the same Idempotency-Key returns the first answer instead of creating a second task.",
          code: "POST /api/v1/tasks\nIdempotency-Key: 5f0c1c1e",
        },
        {
          title: "Private tasks",
          text: "Sign in and the tasks you create are visible only to you. The rule lives in the database queries, so no endpoint can forget it.",
        },
        {
          title: "Signed webhooks",
          text: "Deliveries are signed with HMAC-SHA256, sent in the background and limited to public addresses.",
          code: "X-TaskTracker-Event: task.completed\nX-TaskTracker-Signature-256: sha256=…",
        },
        {
          title: "Observability",
          text: "Prometheus metrics, liveness and readiness probes, and one correlation id in the response, the log and the history.",
        },
      ],
    },
    {
      name: "API",
      icon: "M8 7l-5 5 5 5M16 7l5 5-5 5M14 4l-4 16",
      items: [
        {
          title: "Tasks",
          text: "Filter, search, sort and page. Cursor paging does not skip or repeat tasks when the list changes.",
          code: "GET    /api/v1/tasks?status=Todo&sort=dueDate\nPOST   /api/v1/tasks\nPATCH  /api/v1/tasks/{id}\nDELETE /api/v1/tasks/{id}\nPATCH  /api/v1/tasks/bulk",
          link: ["demo/openapi/v1.json", "OpenAPI document"],
        },
        {
          title: "Accounts",
          text: "Register or sign in, then send the token as a bearer header.",
          code: "POST /api/v1/auth/register\nPOST /api/v1/auth/login\nGET  /api/v1/auth/me",
        },
        {
          title: "Webhooks",
          text: "Up to ten per account, with a delivery log and a test event.",
          code: "POST /api/v1/webhooks\nPOST /api/v1/webhooks/{id}/test\nGET  /api/v1/webhooks/deliveries",
        },
        {
          title: "Errors",
          text: "Every error is a problem details document (RFC 9457) with the id of the request.",
          code: '{\n  "title": "Task not found",\n  "status": 404,\n  "correlationId": "dbb9c35a…"\n}',
        },
      ],
    },
    {
      name: "Architecture",
      icon: "M9 3h6v5H9zM3 16h6v5H3zM15 16h6v5h-6zM12 8v4M6 16v-4h12v4",
      items: [
        {
          title: "Request pipeline",
          text: "Correlation id, security headers, rate limiting and authentication run before the endpoints.",
          link: [`${REPO}/blob/main/docs/ARCHITECTURE.md`, "Read the design decisions"],
        },
        {
          title: "Data",
          text: "SQLite through EF Core with migrations applied at startup. A change and its history entry are saved in one transaction.",
        },
        {
          title: "Delivery",
          text: "GitHub Actions builds, tests, checks packages for known vulnerabilities, smoke-tests the container image and publishes releases.",
          link: [`${REPO}/releases`, "Releases"],
        },
        {
          title: "Limits",
          text: "One instance, no token revocation and no retries for webhooks. They are choices for this size, and they are written down.",
        },
      ],
    },
    {
      name: "Get started",
      icon: "M8 5l11 7-11 7z",
      items: [
        {
          title: "Docker",
          text: "Then open http://localhost:8080. Keep the signing key and pass the same one on every start.",
          code: 'docker run --rm -p 8080:8080 \\\n  -v task-tracker-data:/data \\\n  -e Auth__SigningKey="$(openssl rand -hex 32)" \\\n  ghcr.io/gurmeta/task-tracker-api:latest',
        },
        {
          title: "From source",
          text: "Needs the .NET 10 SDK.",
          code: `git clone ${REPO}.git\ncd task-tracker-api\ndotnet run --project src/TaskTracker.Api`,
        },
        {
          title: "Configuration",
          text: "Everything is set through environment variables.",
          code: "Auth__SigningKey\nConnectionStrings__Default\nRateLimiting__PermitLimit",
          link: [`${REPO}#configuration`, "All settings"],
        },
      ],
    },
  ];

  const $ = (id) => document.getElementById(id);
  const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)");
  let section = 0;
  let item = 0;

  function store(key, value) {
    try {
      if (value === undefined) return window.localStorage.getItem(key);
      window.localStorage.setItem(key, value);
    } catch {
      // Storage can be blocked; the choice then lasts until the page is closed.
    }
    return null;
  }

  function element(tag, props = {}, ...children) {
    const node = Object.assign(document.createElement(tag), props);
    node.append(...children);
    return node;
  }

  function icon(path) {
    const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
    svg.setAttribute("viewBox", "0 0 24 24");
    svg.setAttribute("aria-hidden", "true");
    const shape = document.createElementNS("http://www.w3.org/2000/svg", "path");
    shape.setAttribute("d", path);
    svg.append(shape);
    return svg;
  }

  // A short, soft tick, made in the browser. Off until it is asked for.
  let audio = null;
  function tick(pitch) {
    if (!audio) return;
    const tone = audio.createOscillator();
    const volume = audio.createGain();
    tone.frequency.value = pitch;
    volume.gain.setValueAtTime(0.05, audio.currentTime);
    volume.gain.exponentialRampToValueAtTime(0.0001, audio.currentTime + 0.12);
    tone.connect(volume).connect(audio.destination);
    tone.start();
    tone.stop(audio.currentTime + 0.12);
  }

  function showDetail() {
    const data = SECTIONS[section].items[item];
    const detail = $("detail").cloneNode(false); // a new node restarts the animation
    detail.append(element("h2", { textContent: data.title }), element("p", { textContent: data.text }));
    if (data.image) detail.append(element("img", { src: data.image[0], alt: data.image[1] }));
    if (data.code) detail.append(element("pre", { textContent: data.code }));
    if (data.link) detail.append(element("a", { href: data.link[0], textContent: `${data.link[1]} →` }));
    $("detail").replaceWith(detail);
    [...$("items").querySelectorAll("button")].forEach((button, i) => button.setAttribute("aria-current", String(i === item)));
  }

  function selectItem(index) {
    const count = SECTIONS[section].items.length;
    item = (index + count) % count;
    showDetail();
    tick(660);
  }

  function selectSection(index) {
    section = (index + SECTIONS.length) % SECTIONS.length;
    item = 0;
    [...$("categories").children].forEach((tab, i) => {
      tab.setAttribute("aria-selected", String(i === section));
      tab.tabIndex = i === section ? 0 : -1;
    });
    $("categories").children[section].scrollIntoView({ block: "nearest", inline: "nearest" });
    $("items").replaceChildren(...SECTIONS[section].items.map((data, i) => {
      const button = element("button", { type: "button", className: "item", textContent: data.title });
      button.style.animationDelay = `${i * 45}ms`;
      button.addEventListener("click", () => selectItem(i));
      return element("li", {}, button);
    }));
    showDetail();
    tick(440);
  }

  SECTIONS.forEach((data, i) => {
    const tab = element("button", { type: "button", className: "category" }, icon(data.icon), data.name);
    tab.setAttribute("role", "tab");
    tab.setAttribute("aria-controls", "stage");
    tab.addEventListener("click", () => selectSection(i));
    $("categories").append(tab);
  });

  document.addEventListener("keydown", (event) => {
    if (event.altKey || event.ctrlKey || event.metaKey) return;
    const moves = {
      ArrowLeft: () => selectSection(section - 1),
      ArrowRight: () => selectSection(section + 1),
      ArrowUp: () => selectItem(item - 1),
      ArrowDown: () => selectItem(item + 1),
    };
    // Up and down keep scrolling the page unless the menu has the focus.
    const inMenu = event.target === document.body || event.target.closest?.(".xmb, .items");
    if (moves[event.key] && inMenu) {
      event.preventDefault();
      moves[event.key]();
      if (event.target.closest?.(".xmb")) $("categories").children[section].focus();
      if (event.target.closest?.(".items")) $("items").querySelectorAll("button")[item].focus();
    }
  });

  // Theme: the visitor's choice, otherwise blue for those who prefer a darker screen.
  const themeSwitch = $("theme");
  function applyTheme(theme) {
    document.documentElement.dataset.theme = theme;
    themeSwitch.setAttribute("aria-checked", String(theme === "blue"));
    if (reducedMotion.matches) draw(0);
  }
  themeSwitch.addEventListener("click", () => {
    const theme = document.documentElement.dataset.theme === "blue" ? "silver" : "blue";
    store("site-theme", theme);
    applyTheme(theme);
    tick(550);
  });

  $("sound").addEventListener("click", () => {
    const on = !audio;
    if (on) audio = new AudioContext();
    else {
      audio.close();
      audio = null;
    }
    $("sound").setAttribute("aria-pressed", String(on));
    $("sound").textContent = on ? "Sound on" : "Sound off";
    tick(660);
  });

  function showTime() {
    $("clock").textContent = new Date().toLocaleString("en-GB", {
      day: "numeric", month: "short", hour: "2-digit", minute: "2-digit",
    });
  }

  // Waves: a few ribbons of thin lines that drift past each other, and some floating light.
  const canvas = $("waves");
  const paint = canvas.getContext("2d");
  const sparks = Array.from({ length: 45 }, () => ({ x: Math.random(), y: Math.random(), r: Math.random() * 1.8 + 0.4 }));
  let width = 0;
  let height = 0;

  function resize() {
    const ratio = Math.min(window.devicePixelRatio || 1, 2);
    width = window.innerWidth;
    height = window.innerHeight;
    canvas.width = width * ratio;
    canvas.height = height * ratio;
    paint.setTransform(ratio, 0, 0, ratio, 0, 0);
    draw(performance.now());
  }

  function draw(time) {
    const color = getComputedStyle(document.documentElement).getPropertyValue("--wave").trim();
    const t = time / 1000;
    paint.clearRect(0, 0, width, height);
    for (let ribbon = 0; ribbon < 3; ribbon++) {
      for (let line = 0; line < 14; line++) {
        paint.beginPath();
        for (let x = 0; x <= width + 12; x += 12) {
          const y = height * (0.52 + ribbon * 0.13)
            + Math.sin(x / (240 + ribbon * 90) + t * (0.22 + ribbon * 0.07) + line * 0.09) * (70 - ribbon * 12)
            + Math.sin(x / 130 - t * 0.17 + line * 0.21) * 16
            + line * 3;
          if (x === 0) paint.moveTo(x, y);
          else paint.lineTo(x, y);
        }
        paint.strokeStyle = `rgba(${color}, ${0.05 + (line % 7) * 0.025})`;
        paint.lineWidth = 1;
        paint.stroke();
      }
    }
    paint.fillStyle = `rgba(${color}, 0.55)`;
    for (const spark of sparks) {
      const y = ((spark.y - t * 0.006 * spark.r) % 1 + 1) % 1;
      paint.beginPath();
      paint.arc(spark.x * width + Math.sin(t * 0.3 + spark.y * 20) * 9, y * height, spark.r, 0, Math.PI * 2);
      paint.fill();
    }
  }

  function animate(time) {
    if (!reducedMotion.matches) draw(time);
    window.requestAnimationFrame(animate);
  }

  applyTheme(store("site-theme") ?? (window.matchMedia("(prefers-color-scheme: dark)").matches ? "blue" : "silver"));
  selectSection(0);
  showTime();
  window.setInterval(showTime, 15_000);
  window.addEventListener("resize", resize);
  resize();
  window.requestAnimationFrame(animate);
})();
