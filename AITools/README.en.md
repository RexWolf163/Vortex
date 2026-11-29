# AITools

**Namespace:** `Vortex.Unity.Extensions.Editor.AITools`
**Assembly:** `ru.vortex.aitools`

## Purpose

Toolkit for interacting with external code analysis systems (LLM). Aggregates source code and documentation from a specified directory into text artifacts suitable for passing to a language model. Includes a ready-made prompt for documentation generation.

Capabilities:
- Aggregation of all `.cs` and `.md` files from the selected folder into a single text file
- Recursive subdirectory traversal preserving relative paths
- Separate artifacts for code and documentation
- Results placed outside the project tree (excluded from VCS and build)
- Ready-made prompt for documentation generation

Out of scope:
- Interaction with language model APIs
- Code parsing or analysis
- Source file modification

## Dependencies

- **UniTask** — async processing (`UniTask.Yield()` every 100 files)
- **UnityEditor** — `MenuItem`, `Selection`, `AssetDatabase`

## Architecture

```
AITools/
├── AIContextCreator.cs                  # Editor-only aggregation utility
├── Prompt create docs.md               # Prompt: documentation generation
├── ClaudeCodeSkills/                    # Skills for Claude Code (+ its own README)
└── ZCodeSkills/                         # The same skills adapted for ZCode (+ its own README)
```

The [ClaudeCodeSkills](ClaudeCodeSkills/) subpackage contains a set of Claude Code skills that package Vortex methodologies (layer detection, initial architecture, TZ design with a threat model, layer-by-layer code build from a TZ, quality evaluation) into an executable format. See its own README for details.

The [ZCodeSkills](ZCodeSkills/) subpackage is an adaptation of the code evaluation and TZ design skills for ZCode: the canon is the same, the packaging is `SKILL.md` + `references/`. See its own README for details.

### AIContextCreator

Static class behind `#if UNITY_EDITOR`. Invoked via context menu:
**Assets → Vortex → Debug → Create Context for AI**

On invocation:
1. Scans the selected folder recursively
2. Collects `.cs` files into `{FolderName}_{Timestamp}.txt`
3. Collects `.md` files into `{FolderName}_MD_{Timestamp}.txt`
4. Saves two levels above `Application.dataPath`

Format of each file in the artifact:
```
// ============================================================
// FILE: relative/path/from/Assets/MyFile.cs
// ============================================================
<file contents>
```

## Ready-Made Prompt

The package includes a prompt file for use with language models.

### Prompt create docs.md

Rules for README documentation formatting for Vortex Framework packages:
- Structure of 8 sections (purpose → dependencies → architecture → contract → usage → edge cases)
- Style: academic, factual, no marketing
- Rules for multi-component systems and debug sections
- Core/Unity documentation separation

## Contract

### Input
- One selected folder in the Project Window

### Output
- Two text files outside the project (`.cs` and `.md` artifacts)

### Constraints
- Editor mode only
- Exactly one folder in selection
- Files must be inside `Assets/`

## Edge Cases

| Situation | Behavior |
|-----------|----------|
| 0 or >1 objects selected | Menu item unavailable (validate) |
| File selected instead of folder | Menu item unavailable |
| Folder contains no .cs/.md | `LogWarning`, artifact not created |
| File read error | `LogWarning` for file, remaining files processed |
| >100 files | Async yield every 100 files |
