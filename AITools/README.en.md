# AITools

**Namespace:** `Vortex.Unity.Extensions.Editor.AITools`
**Assembly:** `ru.vortex.aitools`

## Purpose

Toolkit for working with language models on Vortex Framework projects: Claude Code skills that package Vortex methodologies, rules for writing package documentation, and a utility that aggregates source code and documentation into text artifacts for passing to a model.

Capabilities:
- Claude Code skills: layer detection, initial architecture, TZ design with a threat model, layer-by-layer code build from a TZ, code quality and correctness evaluation
- Rules for writing README documentation of Vortex packages
- Aggregation of all `.cs` and `.md` files from the selected folder into a single text file
- Recursive subdirectory traversal preserving relative paths
- Separate artifacts for code and documentation
- Results placed outside the project tree (excluded from VCS and build)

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
├── Prompt create docs.md               # Package documentation rules
└── ClaudeCodeSkills/                    # Skills for Claude Code (+ its own README)
```

The [ClaudeCodeSkills](ClaudeCodeSkills/) subpackage contains a set of Claude Code skills that package Vortex methodologies (layer detection, initial architecture, TZ design with a threat model, layer-by-layer code build from a TZ, quality evaluation) into an executable format. See its own README for details.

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

### Prompt create docs.md

Rules for README documentation of Vortex Framework packages:
- 8-section structure (purpose → dependencies → usage → architecture → contract → editor tools → edge cases)
- Style: academic, factual, no marketing
- Rules for multi-component systems and debug sections
- Core/Unity documentation separation

## Contract

### Input
- A single selected folder in the Project Window

### Output
- Two text files outside the project (`.cs` and `.md` artifacts)

### Constraints
- Editor mode only
- Exactly one folder in the selection
- Files must be inside `Assets/`

## Edge Cases

| Situation | Behavior |
|-----------|----------|
| 0 or >1 objects selected | Menu item unavailable (validate) |
| A file is selected instead of a folder | Menu item unavailable |
| Folder contains no .cs/.md | `LogWarning`, no artifact created |
| File read error | `LogWarning` for the file, the rest are processed |
| >100 files | Async yield every 100 files |
