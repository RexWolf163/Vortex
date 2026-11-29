# ClaudeCodeSkills — skills for designing and assessing Vortex packages

A set of skills for [Claude Code](https://docs.claude.com/claude-code), Anthropic's CLI agent. The skills automate routine work around Vortex: picking the right architectural layer for a new system, designing new packages by canon, authoring a TZ, building code layer by layer from a TZ, and assessing code along two axes — **form** (metrics/patterns) and **behavior** (soundness of logical threads).

This folder holds the **source** of the skills. To make Claude Code use them, copy each skill into one of the standard skill directories — see «Installation».

## Contents

| Skill | Purpose | Triggers |
|-------|---------|----------|
| [vortex-layer-detect](vortex-layer-detect/SKILL.md) | Pick the architectural layer (1/2/3) for a new Vortex system before any code is written | "let's add system X", "new subsystem Y", "I want a package for Z" in a Vortex context |
| [vortex-initial-architecture](vortex-initial-architecture/SKILL.md) | Design the initial architecture of a Vortex package via the canonical algorithm (Stage 0 + 7 steps) | "design the architecture", "lay out the package structure", "sketch system X" |
| [code-quality](code-quality/SKILL.md) | Strict assessment of Unity code **form** by formula with an architectural multiplier. 4 branches by size (≤3000 LOC / 3000–10000 / partial / subjective) | "assess code quality", "run the criteria", "check the package quality" |
| [applied-quality](applied-quality/SKILL.md) | Assessment of **applied** quality (behavior) via the "Scenario Soundness" canon: tracing logical threads entry→exit, entanglement, staging, recursion (catastrophe cap). 3 branches by size (mono ≤2000 / sharding with graph reconstruction 2000–10000 / partial) | "assess correctness of the package", "check the system for logic/adequacy/rightness", "where does it break in practice" |
| [tz-design](tz-design/SKILL.md) | Authoring a technical specification (TZ) for a new feature/subsystem, or a self-audit of an existing TZ. Two-tier document structure, calibrated to target maturity. System boundaries are the user's decision for each candidate separate system. For systems with external input or a guarding role — a threat model and a hardening boundary (TZ section 6a) | "write it up as a TZ", "make a TZ", "draft a technical spec", "review this TZ", "assess the TZ for completeness" |
| [tz-build](tz-build/SKILL.md) | Layer-by-layer build of a package's code from a closed TZ: 9 iterations from primitives to core logic; every confirmation point is a stop, deviations from the canon only with the user's consent. Before core logic — a dynamics table for approval. After each iteration — compile and assess with an independent agent (structural check or applied-quality; for buses and core logic — a model stronger than Sonnet or two independent passes). On the developer's explicit demand — automatic mode: forks are decided by a council of three agents. Keeps a build log | "build the code from the TZ", "build the package from the TZ", "implement the TZ", "layer-by-layer build" |

## Workflow

```
New Vortex system
  └─► vortex-layer-detect           (decide layer)
        └─► vortex-initial-architecture  (design package)
              └─► tz-design             (author the TZ, close open questions)
                    └─► tz-build              (build code from the TZ in iterations; per-iteration assessments inside)
                          ├─► code-quality      (assess FORM: metrics, patterns, coupling — code "at rest")
                          └─► applied-quality   (assess BEHAVIOR: threads entry→exit, entanglement, recursion — code "in motion")
```

- **vortex-layer-detect** — first step when adding any new system. MUST run before code generation. If the system accepts external data or itself serves as protection, the skill notes that a threat model and a polishing boundary are mandatory for it.
- **vortex-initial-architecture** — after the layer is fixed. Produces the structure (bus, config, controller, model, presets, interface, views). For systems with external input or a protective role it adds a "Threat model and polishing boundary" section. The controller implements an interface by default; dropping the interface requires the user's confirmation.
- **code-quality** — after implementation (or for auditing). Assesses the **form** of the code: metrics, structure, patterns, coupling. A 0–10 score with an architectural-defect breakdown.
- **applied-quality** — after implementation (or for auditing). Assesses the **behavior** of the code: soundness of logical threads entry→exit, staging, thread entanglement, and recursion (catastrophe cap). Evidence is **failure scenarios** (what breaks on re-entry/error/race), not abstract counts.
- **tz-design** — authoring a TZ for a feature/subsystem or auditing an existing one. Can also be used outside the code flow; to build code, the TZ must be closed (no open questions). The TZ boundary implied by the request wording is not treated as a decision: the critical review must include a "Candidate separate systems" section. A candidate is a part that has a real second consumer, or meets two of three signs: its own data with its own lifecycle, a different owner of the responsibility, testable on its own. For each candidate the user chooses: a chapter of this TZ, a separate TZ before this one, or a consumer out of scope (then the TZ describes only the seam). The review does not close without a decision on every candidate; if there are none, that is stated explicitly with the reason. Splitting one system into layers is vortex-layer-detect's job. For systems that take external input or act as a guard (allow-list, authorization, filter) the TZ fixes a threat model: input sources, cost of an error, safe failure direction, supported input classes and "out of model", platform assumptions, and a **hardening boundary** — the "good enough" criterion for assessments after implementation.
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
2. Re-sync into `~/.claude/skills/<name>/` (or `.claude/skills/<name>/`).

Symlinks via `mklink` (Windows) or `ln -s` (Unix) work too, but complicate IDE editing and git history — a plain copy is recommended.

## Related project files

- `Критерии_оценки_кода_Unity.md` — canonical formulas for code quality. Not part of the repository; the `code-quality` skill inlines them.
- `vortex-context.md` and `architecture_context.md` — architectural foundations behind `vortex-layer-detect` and `vortex-initial-architecture`. Not part of the repository (the author's local documents); their canon is carried into the skill texts.

## Versioning

Skills are versioned with the Vortex package (via git history of files in this folder). The `description` frontmatter field is a trigger signal for Claude Code — change it carefully, as it affects how the model recognizes the skill.
