# ClaudeCodeSkills — skills for designing and assessing Vortex packages

A set of skills for [Claude Code](https://docs.claude.com/claude-code), Anthropic's CLI agent. The skills automate routine work around Vortex: picking the right architectural layer for a new system, designing new packages by canon, authoring a TZ, building code layer by layer from a TZ, assessing code along two axes — **form** (metrics/patterns) and **behavior** (soundness of logical threads), checking domain purity, and two 0–10 gauges: the **tension meter** — how complex a system is according to its TZ, and the **thermometer** — the load a finished package carries in the project.

This folder holds the **source** of the skills. To make Claude Code use them, copy each skill into one of the standard skill directories — see «Installation».

## Contents

| Skill | Purpose | Triggers |
|-------|---------|----------|
| [vortex-layer-detect](vortex-layer-detect/SKILL.md) | Pick the architectural layer (1/2/3) for a new Vortex system before any code is written | "let's add system X", "new subsystem Y", "I want a package for Z" in a Vortex context |
| [vortex-initial-architecture](vortex-initial-architecture/SKILL.md) | Design the initial architecture of a Vortex package via the canonical algorithm (Stage 0 + 7 steps) | "design the architecture", "lay out the package structure", "sketch system X" |
| [code-quality](code-quality/SKILL.md) | Strict assessment of code **form** by formula with an architectural multiplier. Shared formulas and thresholds, the platform comes as a swappable profile: Unity, web frontend, web backend (Node), Go. 4 branches by size (≤3000 LOC / 3000–10000 / partial / subjective) | "assess code quality", "run the criteria", "check the package quality" |
| [applied-quality](applied-quality/SKILL.md) | Assessment of **applied** quality (behavior) via the "Scenario Soundness" canon: tracing logical threads entry→exit, entanglement, staging, recursion (catastrophe cap). One shared canon core, the platform comes as a swappable profile: Unity, web frontend, web backend (Node), Go. 3 branches by size (mono ≤2000 / sharding with graph reconstruction 2000–10000 / partial) | "assess correctness of the package", "check the system for logic/adequacy/rightness", "where does it break in practice" |
| [tz-design](tz-design/SKILL.md) | Authoring a technical specification (TZ) for a new feature/subsystem, or a self-audit of an existing TZ. Two-tier document structure, calibrated to target maturity. System boundaries are the user's decision for each candidate separate system. For systems with external input or a guarding role — a threat model and a hardening boundary (TZ section 6a). Built-in tension meter (tz-complexity): a short count on every block change, a full one when a phase closes; at complexity 8+ — an offer to look for simplifications | "write it up as a TZ", "make a TZ", "draft a technical spec", "review this TZ", "assess the TZ for completeness" |
| [tz-complexity](tz-complexity/SKILL.md) | **Tension meter** — how complex a system is according to its TZ, 0–10. A mechanical count: base (models, fields, consumers, settings, dependencies), areas, invariants (they soften the base), extension seams (fields by traversal, actions, markers), markers outside seams; a Gompertz curve calibrated on reference TZs. It reads the TZ text (Russian or English), so it does not depend on the platform or programming language. Development tools (editor tools in a game project) count separately, as a tooling overdrive. Output — a scale in the zone's colour; on request — a contribution table and, at 8+, the problems to expect when working from the TZ as it stands. Built into tz-design | "assess TZ complexity", "tension meter", "run the TZ through the tension meter" |
| [package-load](package-load/SKILL.md) | **Thermometer** — a finished package measured from its code, two 0–10 readings: **heat** (the breakage points the project actually uses, plus a consumer contribution "in layers" — each next consumer adds its own part with a decreasing weight) and **cooling** (the ability not to heat up: few breakage points by design; invariants, guards and early exits raise it). One shared model, the platform comes as a swappable profile: Unity, web frontend, web backend (Node), Go; the scale is calibrated on Unity packages, on the other platforms the zones are approximate. Development tools (editor tools in Unity) count as a tooling overdrive (extra heat). Output — heat and cooling scales; on request — contributions and a breakage block: from heat 4 — "increased attention to possible failures is recommended", from 7 (or at cooling ≤ 2) — "frequent breakages are expected outside the happy path" | "thermometer", "package heat", "package cooling", "measure package X" |
| [domain-purity](domain-purity/SKILL.md) | Domain purity and node atomicity: a map of subject areas, a check of every node for crossing area boundaries and mixing responsibilities, score √(100/A). Built into tz-design (over the TZ decomposition) and tz-build (iterations 5–9) | "check domain purity", "analyse node atomicity", "check the domain boundaries of package X" |
| [tz-build](tz-build/SKILL.md) | Layer-by-layer build of a package's code from a closed TZ: 9 iterations from primitives to core logic; every confirmation point is a stop, deviations from the canon only with the user's consent. Before core logic — a dynamics table for approval. After each iteration — compile and assess with an independent agent (structural check or applied-quality; for buses and core logic — a model stronger than Sonnet or two independent passes). On the developer's explicit demand — automatic mode: forks are decided by a council of three agents. Keeps a build log | "build the code from the TZ", "build the package from the TZ", "implement the TZ", "layer-by-layer build" |

## Workflow

```
New Vortex system
  └─► vortex-layer-detect           (decide layer)
        └─► vortex-initial-architecture  (design package)
              └─► tz-design             (author the TZ, close open questions; inside — domain-purity and the tz-complexity tension meter)
                    └─► tz-build              (build code from the TZ in iterations; per-iteration assessments and domain-purity inside)
                          ├─► code-quality      (assess FORM: metrics, patterns, coupling — code "at rest")
                          ├─► applied-quality   (assess BEHAVIOR: threads entry→exit, entanglement, recursion — code "in motion")
                          └─► package-load      (assess LOAD: heat in the project and the package's cooling — thermometer)
```

- **vortex-layer-detect** — first step when adding any new system. MUST run before code generation. If the system accepts external data or itself serves as protection, the skill notes that a threat model and a polishing boundary are mandatory for it.
- **vortex-initial-architecture** — after the layer is fixed. Produces the structure (bus, config, controller, model, presets, interface, views). For systems with external input or a protective role it adds a "Threat model and polishing boundary" section. The controller implements an interface by default; dropping the interface requires the user's confirmation.
- **code-quality** — after implementation (or for auditing). Assesses the **form** of the code: metrics, structure, patterns, coupling. A 0–10 score with an architectural-defect breakdown. The multiplier: a type of architectural marker halves the score once, every further occurrence of the same type takes 10% off; red flags take 10% off per type, repeats are not counted. Not limited to Unity: the platform is set by a profile (see "code-quality platform profiles").
- **applied-quality** — after implementation (or for auditing). Assesses the **behavior** of the code: soundness of logical threads entry→exit, staging, thread entanglement, and recursion (catastrophe cap). Evidence is **failure scenarios** (what breaks on re-entry/error/race), not abstract counts. Not limited to Unity: the platform is set by a profile (see "applied-quality platform profiles").
- **tz-design** — authoring a TZ for a feature/subsystem or auditing an existing one. Can also be used outside the code flow; to build code, the TZ must be closed (no open questions). The TZ boundary implied by the request wording is not treated as a decision: the critical review must include a "Candidate separate systems" section. A candidate is a part that has a real second consumer, or meets two of three signs: its own data with its own lifecycle, a different owner of the responsibility, testable on its own. For each candidate the user chooses: a chapter of this TZ, a separate TZ before this one, or a consumer out of scope (then the TZ describes only the seam). The review does not close without a decision on every candidate; if there are none, that is stated explicitly with the reason. Splitting one system into layers is vortex-layer-detect's job. For systems that take external input or act as a guard (allow-list, authorization, filter) the TZ fixes a threat model: input sources, cost of an error, safe failure direction, supported input classes and "out of model", platform assumptions, and a **hardening boundary** — the "good enough" criterion for assessments after implementation.
- **tz-complexity (tension meter)** — how complex a system is according to its TZ, scale 0–10: 🟦 easy · 🟩 moderate · 🟨 acceptable · 🟧 complex · 🟥 sky-high. The whole system is counted, not the change; invariants lower the score by at most 30 % of the base, and an incomplete list raises it. Inside tz-design: a short count (⚡) after every block that is formed or changed — only for the inputs it touches; a full count when a phase closes (📐, 🏁) and in a self-audit; at 8+ tz-design offers to look for simplifications, invariants first if their coverage is incomplete. On its own — an assessment of a finished TZ: it offers no simplifications, and at 8+ the detailed output shows the problems to expect when working from the TZ as it stands. With the user's confirmation the raw counts go into the TZ as an appendix, so the score can be recomputed without reconstructing the inputs. The skill needs no platform profiles: it reads the TZ text, not code; the one condition is that the TZ follows tz-design. The curve is fitted on TZs of game systems, so for a TZ from another domain (a web service, a library) the output carries the note "scale not verified for this domain".
- **package-load (thermometer)** — after implementation or for auditing. **Heat** is the chance of failure in the project: the breakage points the project actually uses (the union over all consumers), plus a consumer contribution: a point used by several consumers is read by each of them its own way. The contribution is added "in layers": the heaviest consumer is already in the union, each next one adds its own part with a decreasing weight, so a new consumer never cools the package, and a crowd of narrow consumers heats it moderately. The heat scale is calibrated to be read without knowing how the skill works inside: working packages land in the normal and warm zones, overheating is left for genuinely unstable platforms. An unused package is cold. **Cooling** is the package's ability not to heat up: how few breakage points it has by design when one consumer uses every open seam and API plane. Code invariants (checks, guards, early exits, constraints in XML) soften the base and damp the width of seams and planes — up to 7 times at full coverage. The ideal is strong cooling at any number of consumers. Platforms of tens of thousands of lines drive cooling to zero by their base alone — for them heat over the used part is what tells. It does not measure code quality — that is code-quality and applied-quality. Not limited to Unity: the platform is set by a profile (see "package-load platform profiles").
- **domain-purity** — analysis of domain purity and node atomicity by criteria, without an exception table; calibrated by precedents. Built into tz-design (design mode) and tz-build (the "area" column at step B, a full check with a score in iterations 5–9); on its own — on direct request.

### Tension meter ↔ thermometer — different scales

| | tz-complexity (tension meter) | package-load (thermometer) |
|---|---|---|
| Measures | task complexity from the TZ | the load of a finished package in the project |
| Input | TZ text | package code and calls to it across the project |
| Readings | one: complexity | two: heat and cooling |
| Invariants | the TZ table and constraint phrases in the text | explicit checks, early exits, XML docs |
| Development tools (editor tools in Unity) | tooling overdrive on complexity | tooling overdrive: extra heat and lost cooling |
| Platform | any: counts from the TZ text, no profiles | a swappable profile: Unity, web frontend, web backend, Go |

The scales are calibrated separately and are not comparable: TZ invariants cannot be recovered from code.
- **tz-build** — building code from a closed TZ. Does not start if the TZ has open questions (→ tz-design). If the layer is undefined: a Vortex project → vortex-layer-detect, otherwise the skill proposes a layer split for approval. Runs in 9 iterations: abstractions (classes/structs, then interfaces) → models → presets → model-changing logic → editor sugar → buses and thin controllers → core logic → polishing. Before each iteration — a search for existing samples in READMEs/XML docs (by the iteration's types and by the TZ's behavioral requirements for them), a list of deviations from the canon and a type table for confirmation; hybrid types (data + logic) are placed in the latest of their iterations once their hybrid status is confirmed. The contract of the core-logic controller is formed together with the bus (iteration 7): an interface by default, a controller with stub methods only when dropping the interface has been confirmed; at the end of the iteration the contract is checked for thickness and redundancy. Before the core-logic code (iteration 8) a dynamics table is approved: state transitions, the single writer of each state, the moment of notifications relative to writing a transition, re-entry from notifications. After the iteration — compile and assess with an independent agent: a structural check for iterations without dynamics, applied-quality for those with dynamics, both skills over the whole package in polishing. Iterations 1–6 and 9 are assessed by one Sonnet agent; iterations 7–8 by a model stronger than Sonnet or, if none is available, by two independent passes with the score difference shown. Findings are grouped by root decision, and recurring ones mean revising the decision rather than patching; Minor findings come as two lists — "fix" (a single sensible fix, one answer for the whole list) and "choose" (options with a recommendation). If the TZ has a threat model (section 6a), input findings beyond its boundary are downgraded to Minor and do not block; a finding that shows the boundary is wrong leads to revising the model in the TZ. Strict mode: the user's answer is never predicted, silence and "ok" are not consent. Answers to canon gaps accumulate in the principles memo (`<build folder>\architecture-principles.md`); state, approved deviations, the dynamics table and assessment results live in the build log (`<build folder>\<Package>_build.md`), which lets a build resume in a new session. The build folder is asked once per project and kept in the project memory.

  **tz-build automatic mode.** It is enabled only by an unambiguous demand from the developer that names the mode itself ("automatic mode", "build in auto mode"). "Do it yourself", "as recommended", silence and "ok" do not enable it; the demand is stated anew for every build. In this mode:
  - at every fork, instead of asking the user, a council of three agents is convened on the lead's model. "Practice" (best practice) and "Context" (TZ, build log, canon, code) check the lead's recommendation; "Independent" sees neither the options nor the recommendation and looks for a solution on its own;
  - the lead decides: all three agree — their option is taken, even against the lead's recommendation; two against one — the option of the two, unless the third's argument is confirmed by checking the code and the TZ; all three differ — the lead chooses, and the project canon outweighs general practice; two or more answer "a human is needed" — a stop and a question to the user;
  - of the Minor findings only those destructive to the process are fixed (a crash, a hang, data corruption, a growing leak, a broken TZ invariant); findings about comfort and over-insurance are skipped and listed in the build log;
  - the mode does not lift these stops: the entry gate, git and documentation, a Critical not closed after a fix and re-assessment, a second "trend" trigger, a third "fix → assess" round within one iteration;
  - every decision is written to the build log with the "auto" mark; at the end of development a synopsis of the key automatic decisions is given — no more than 1500 characters.

### code-quality ↔ applied-quality — twins, different axes

They measure **different** things and do not overlap:

| | code-quality | applied-quality |
|---|---|---|
| Axis | **form** (code at rest) | **behavior** (code in motion) |
| Method | deterministic (metrics/formulas) | semantic (tracing threads entry→exit) |
| Catches | Fat Interface, DIT, allocations, dupes | dangling refs, races, re-entry leaks, over-fetch, staging, recursion |

The twins' triggers are **similar**, so both skills confirm direction at the start (section 0 of each): the word "**quality / architecture / metrics**" → code-quality; "**correctness / logic / adequacy / rightness / entanglement / what breaks**" → applied-quality. On an ambiguous phrasing the skill asks one clarifying question before analyzing. A full picture of a package = run both.

### applied-quality platform profiles

The applied-quality canon (axes, staging, entanglement, catastrophe cap, formula) is the same for every platform and lives in `SKILL.md`. Everything platform-specific is moved into profiles under `applied-quality/profiles/`:

| Profile | File | Target |
|---|---|---|
| Unity | `unity.md` | C# code of a Unity project, Vortex packages included |
| Web frontend | `web-frontend.md` | code running in the browser: React, Vue, Svelte, Angular (RxJS included), vanilla |
| Web backend | `web-backend.md` | server code on Node: Express, Nest, Fastify, Next/Nuxt API routes; long-lived process and serverless |
| Go | `go.md` | services (HTTP/gRPC), workers, consumers, daemons, CLI |

- **Profile choice** is automatic, before the size count: `.cs` in a Unity project → Unity, `.go` → Go, TS/JS — by where it runs (browser or server). A target spanning several platforms (fullstack, frontend + Go service) is assessed with each side's profile, one score, one shared thread graph. A platform with no profile (Python, Java, mobile clients) — the closest profile marked "approximate assessment", or no run, as the user chooses.
- **Profile structure** is the same for all, P1–P10: size count, sharding seams, entry/exit vocabulary, auxiliary code, axis markers, mapping of techniques to staging subtypes, entanglement writers and channels, recursion markers, reference primitives, out of scope.
- **A profile is a vocabulary, not an exception:** it defines what a canon term is on the platform and adds markers, but it does not change weights, multipliers or the cap, and it does not drop findings.
- **A new profile** is a new file in `profiles/` with sections P1–P10, a row in the table and a selection rule in §0а of `SKILL.md`.

### code-quality platform profiles

The code-quality canon (formulas of the four categories, thresholds, weights, architectural multiplier, final formula) is the same for every platform and lives in `SKILL.md`. Everything platform-specific is moved into profiles under `code-quality/profiles/` — the same four platforms and the same profile selection rules as applied-quality:

| Profile | File | What counts as a "class" |
|---|---|---|
| Unity | `unity.md` | a C# `class` |
| Web frontend | `web-frontend.md` | a class, a component, a hook or composable, a store, a module of functions |
| Web backend | `web-backend.md` | a class, a factory, a module of functions |
| Go | `go.md` | a type with behavior, a package function set; "inheritance" is struct embedding |

- **Profile structure** is the same for all, F1–F9: size count, mapping of code units, documentation, counters for categories 2–3, the hot path of category 4, extensibility pre-check, forms of architectural markers, platform red and yellow flags, grep templates.
- **Thresholds are shared.** A profile only defines the code units and how to count; it does not change formulas, thresholds (15 interface members, 30 fields, etc.) or multipliers. Scores stay comparable across platforms, but some criteria are skewed on particular platforms: in Go the `if err != nil` checks raise cyclomatic complexity, and there is almost no inheritance.
- **Category 4** is defined through the "hot path": every frame in Unity, rendering and high-frequency handlers on the frontend, request handlers on the server.
- **The extensibility pre-check** is not tied to a particular engine: how a service is obtained and substituted is first determined from the project's code, and the search templates for it come from the profile.
- **A new profile** is a new file in `profiles/` with sections F1–F9, a row in the table and a selection rule in section 0а of `SKILL.md`.

The thresholds have not yet been calibrated on real web and Go projects: the profiles carry over definitions, not a verified scale.

### package-load platform profiles

The thermometer model (inputs, formulas, curves, zone thresholds, output) is the same for every platform and lives in `SKILL.md`. Platform-specific definitions are moved into profiles under `package-load/profiles/` — the same four platforms as code-quality and applied-quality:

| Profile | File | Scale |
|---|---|---|
| Unity | `unity.md` | calibrated on reference packages |
| Web frontend | `web-frontend.md` | not calibrated |
| Web backend | `web-backend.md` | not calibrated |
| Go | `go.md` | not calibrated |

- **Profile structure** is the same for all, T1–T10: package boundary, base (models, fields, settings, dependencies), consumers, forms of invariants, seams, planes, visibility for the field traversal, marker signs, tooling overdrive, calibration status.
- **A profile is a vocabulary:** it defines what counts on the platform as a package, a consumer, a dependency, an invariant, a seam and a plane; it does not change formulas, curve constants or thresholds.
- **A scale without references.** On a platform where no package has been measured, readings carry the note "scale not calibrated: zones are approximate". Packages of one platform can be compared with each other; comparison with Unity packages and absolute zones cannot be relied on.
- **Verifying the scale** is described in the skill: measure three or four packages of the platform whose behavior is known from experience (a stable one, a loaded working one, a problematic one, an unused one). Curve constants change only with the user's confirmation.
- **A package with two sides** (client and server) is measured as two packages, each with its own profile.

## Installation

Claude Code loads skills from two locations:

| Scope | Path | When to use |
|-------|------|-------------|
| User | `~/.claude/skills/<skill-name>/SKILL.md` | All projects for current user |
| Project | `<project-root>/.claude/skills/<skill-name>/SKILL.md` | Only this project (committed to repo) |

**Manual install:**

```bash
# User-level (all projects)
cp -r Vortex/AITools/ClaudeCodeSkills/vortex-layer-detect ~/.claude/skills/
cp -r Vortex/AITools/ClaudeCodeSkills/vortex-initial-architecture ~/.claude/skills/
cp -r Vortex/AITools/ClaudeCodeSkills/code-quality ~/.claude/skills/
cp -r Vortex/AITools/ClaudeCodeSkills/applied-quality ~/.claude/skills/
cp -r Vortex/AITools/ClaudeCodeSkills/tz-design ~/.claude/skills/
cp -r Vortex/AITools/ClaudeCodeSkills/tz-build ~/.claude/skills/
cp -r Vortex/AITools/ClaudeCodeSkills/tz-complexity ~/.claude/skills/
cp -r Vortex/AITools/ClaudeCodeSkills/package-load ~/.claude/skills/
cp -r Vortex/AITools/ClaudeCodeSkills/domain-purity ~/.claude/skills/

# Project-level (current project only)
mkdir -p .claude/skills
cp -r Vortex/AITools/ClaudeCodeSkills/* .claude/skills/
```

After copying, Claude Code picks up the skills on next launch. List active skills via `/skills` in the CLI.

## Platform

The skills are written for **Claude Code** and use its tools (`Agent`, `Bash`, `Grep`, `Read`, `Edit`, `Write`, `Glob`). Delegation conventions use `subagent_type=Explore`/`general-purpose` with a model hint (`haiku`/`sonnet`/`opus`).

For other LLM agent platforms (Cursor, Continue, OpenAI Assistants, Cline, Aider) you'll need to adapt:
- Replace tool calls with platform equivalents.
- Replace delegation (subagent with model X) with the available mechanism.
- The content (formulas, checklists, Vortex canon) ports unchanged.

## Skill lifecycle

`Vortex/AITools/ClaudeCodeSkills/` is the **source of truth**. To change a skill:

1. Edit the file here.
2. Re-sync the whole skill folder into `~/.claude/skills/<name>/` (or `.claude/skills/<name>/`), not just `SKILL.md`: applied-quality, code-quality and package-load each have a `profiles/` folder next to it, and without it the skill cannot pick a profile.

Symlinks via `mklink` (Windows) or `ln -s` (Unix) work too, but complicate IDE editing and git history — a plain copy is recommended.

## Related project files

- `Критерии_оценки_кода_Unity.md` — canonical formulas for code quality. Not part of the repository; the `code-quality` skill inlines them.
- `vortex-context.md` and `architecture_context.md` — architectural foundations behind `vortex-layer-detect` and `vortex-initial-architecture`. Not part of the repository (the author's local documents); their canon is carried into the skill texts.

## Versioning

Skills are versioned with the Vortex package (via git history of files in this folder). The `description` frontmatter field is a trigger signal for Claude Code — change it carefully, as it affects how the model recognizes the skill.
