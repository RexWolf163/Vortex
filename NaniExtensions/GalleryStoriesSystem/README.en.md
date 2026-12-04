# GalleryStoriesSystem

**Namespace:** `Vortex.NaniExtensions.GalleryStoriesSystem.*`
**Assembly:** `ru.vortex.nani.gallery.stories` (define: `USING_NANINOVELL`)
**Package type:** consumer for [GallerySystem](../../Sdk/GallerySystem/README.en.md) — narrative gallery cards

---

## Purpose

The third gallery content type — **narrative cards**: a preview tile in the gallery grid; on click, the player replays a short nani script (dialog scene, memory, flashback). Example: a scenes gallery in a visual novel, where previously seen lines and dialogues are available for replay.

Features:

- **`GalleryStoryModel`** implements `IGalleryEntry` from GallerySystem — enters the gallery pool automatically.
- **`GalleryStoryPreset`** holds the standard `RecordPreset<T>` fields plus a string path to the nani script (`Script.Path`).
- **Driver-neutral path** instead of a direct reference to `Naninovel.Script`. Reason: Naninovel manages Script instance lifetime itself (`ScriptPlayer.ResetService()` in `OnLoadGame` may unload a loaded script), after which the direct reference becomes fake-null. The string is always valid.
- **Designer UX**: the path is picked from a dropdown of the Naninovel script registry (`ResourcePopup`, as in the quest logics); the "Find" button next to it selects the script asset in the Project window.
- **InfoBox validation**: the preset shows path status (empty / ok / not found) with the found script name.
- **Direct `NaniWrapper` call** — no bus/viewer intermediary: `model.Show()` → `NaniWrapper.PlayScript(scriptPath)`, `model.Hide()` → `ScriptPlayer.Stop()`. Naninovel owns the UI, nothing to coordinate.

Out of scope:

- **UI for playing the nani script** — Naninovel provides its own UI (`ScriptPlayer` + `TextPrinter` + other services) end-to-end. The package doesn't touch it.
- **Card unlocking** — `RecordMarksSystem`; this package doesn't write there.
- **ScriptPlayer control** — delegated to `NaniWrapper.PlayScript` (which gates Load→Play, mutes spurious Stop events, and handles empty paths cleanly).

---

## Dependencies

| Dependency | Purpose |
|---|---|
| `Vortex.Sdk.GallerySystem` | `IGalleryEntry` contract |
| `Vortex.Core.DatabaseSystem` | `Record`, entry into the gallery pool |
| `Vortex.Unity.DatabaseSystem` | `RecordPreset<T>` (its `GetData()` copies preset fields into the model via `ObjectExtCopy.CopyFrom`) |
| `Vortex.NaniExtensions.Core` | `NaniWrapper.PlayScript`, `NaniWrapper.ScriptPlayer.Stop` |
| Naninovel | `Script` (auto-referenced) |
| Odin Inspector | `[InlineButton]`, `[InfoBox]` (auto-referenced) |
| UniTask | For `Forget()` fire-and-forget |

---

## Creating a card (for the designer)

1. **Create the preset:** Project → Create → Database → Gallery → Story. You get a `GalleryStoryPreset`.
2. **Fill the base fields:** Name, Description, Icon (preview for the gallery tile).
3. **Pick the nani script** in the `Script Path` dropdown — the list of scripts from the Naninovel registry. The field stores the script path (`Script.Path`). With a path set, the "Find" button next to it selects the script asset in the Project window.
4. **Check the InfoBox under `scriptPath`:**
   - Green (Info) — "OK: `<script_name>` (Path: `<path>`)" — the path is correct, the script is found in the project.
   - Yellow (Warning) — "Path to the script is not set".
   - Red (Error) — "Script with Path not found in the project" — the path is set but no nani script with such Path exists. The script may have been deleted or renamed.
5. **Unlock mark:** `RecordMarksSettings` must contain a mark that story mechanics will apply to the card's `GuidPreset`. The gallery scene designer specifies that mark in `GalleryView.marks`.

The card enters `GalleryView` automatically when its type is allowed and its `GuidPreset` is tagged with a listed mark. Clicking "Show" on the gallery card (`GalleryCardView.Show`) triggers `entry.Show()` → the nani script starts.

---

## Architecture

```
GalleryStoryPreset (SO)
    ├── [SerializeField] Icon (preview)         — from RecordPreset<T> base
    └── [SerializeField, ResourcePopup, InlineButton("Find"), InfoBox]
        private string scriptPath                — driver-neutral Script.Path string (registry dropdown)
                    │
                    │   Database.GetRecords → RecordPreset<T>.GetData()
                    │       ↓
                    ▼
GalleryStoryModel (Record, IGalleryEntry)
    ├── GuidPreset, Icon, Name, Description     — from Record, filled by GetData() → ObjectExtCopy.CopyFrom
    ├── ScriptPath { get; internal set; }       — copy of the preset's same-named property (same CopyFrom)
    ├── [NonSerialized] _active                 — our script has actually started (race guard)
    ├── Show()      → Show(CancellationToken.None)
    ├── Show(ct)    → _active=false; +sub OnNaniStart/OnNaniStop → PlayScript(ScriptPath, token: ct).Forget()
    │                     │
    │                     ├─ HandleNaniStart ─(PlayedScript.Path == ours)─→ _active=true; -unsub Start
    │                     │
    │                     └─ HandleAutoStop  ─(!_active — foreign stop before our start)─→ ignore
    │                          └─(_active && our script no longer playing)─→ -unsub both → Hide() (no-op)
    │
    └── Hide()      → if PlayedScript.Path == ScriptPath → ScriptPlayer.Stop(); else no-op
                    │
                    ▼
Naninovel (owns the UI channel: printers, actors, audio — out of scope for this package)
```

Two layers shorter than `GallerySpritesSystem`: no bus, no viewer, no controller extension. Naninovel is its own UI — nothing to coordinate.

---

## Contract

### `GalleryStoryModel : Record, IGalleryEntry`

```csharp
public class GalleryStoryModel : Record, IGalleryEntry
{
    // GuidPreset, Name, Description, Icon — inherited from Record
    public string ScriptPath { get; internal set; }   // from GalleryStoryPreset.ScriptPath

    public void Show();                        // NaniWrapper.PlayScript(ScriptPath).Forget()
    public void Show(CancellationToken ct);    // with cancellation token
    public void Hide();                        // Stop only if PlayedScript.Path == ScriptPath
}
```

### `GalleryStoryPreset : RecordPreset<GalleryStoryModel>`

```csharp
public class GalleryStoryPreset : RecordPreset<GalleryStoryModel>
{
    [SerializeField, ResourcePopup(ScriptsConfiguration.DefaultPathPrefix)]
    [InlineButton("FindScript", "Find", ShowIf = ...), InfoBox(...)]
    private string scriptPath;

    public string ScriptPath => scriptPath;
}
```

### Invariants

- **I1.** `ScriptPath` is read-only from outside: the setter is internal. The property name must match on the model and the preset — `RecordPreset<T>.GetData()` calls the shared `ObjectExtCopy.CopyFrom` (it never sees a model's own `CopyFrom`: a call on `T : Record` binds to the extension), which copies the preset's public properties into same-named model properties.
- **I2.** The serialized SO stores only the `scriptPath` string; references to `Naninovel.Script` are not saved.
- **I3.** `Show`/`Hide` are synchronous (as `IGalleryEntry` requires). The async `PlayScript` goes into `Forget()` — the model doesn't block its caller.
- **I4.** `Show` subscribes the model to `NaniWrapper.OnNaniStart` and `OnNaniStop`; when **our** script finishes — auto-`Hide()`. Lifecycle is symmetric: `Show → (nani finished) → Hide()`, no external call required.
- **I5.** Auto-`Hide` is idempotent with a manual `Hide`: if the player clicked "Close" → `Stop()` → OnNaniStop → HandleAutoStop → `Hide()` — the second `Hide` no-ops (PlayedScript is already null).
- **I6.** Race guard `_active`: auto-`Hide` fires only after our script has actually started (`OnNaniStart` with `PlayedScript.Path == ScriptPath` → `_active = true`, unsubscribe from Start). A foreign `OnNaniStop` in the window between `Show` and our script's start (while `PlayScript` gates Load→Play), with `_active == false`, is ignored — the subscription isn't torn down prematurely. `_active` is `[NonSerialized]`, not saved; it resets at the start of every `Show`, and a stale subscription is inert while `_active == false`.

---

## Edge cases

| Situation | Behavior |
|---|---|
| Empty `ScriptPath` | `NaniWrapper.PlayScript` logs an error and returns; the script won't start |
| `ScriptPath` points to a deleted nani script | Naninovel throws "Failed to get resource" to the log; NaniWrapper treats it as absence |
| "Find" with a path that has no script | Warning in the console, selection unchanged; the InfoBox under the field is red |
| Nani script unloaded between shows | The package stores only the string; the next `Show` makes Naninovel reload the script by path. This architecture solves the unload issue |
| "Show" clicked while a script is active | `NaniWrapper.PlayScript` gates launches: until one Load→Play completes, the next one waits |
| Our script has actually started | `OnNaniStart` with `PlayedScript.Path == ScriptPath` → `_active = true`, unsubscribe from `OnNaniStart` |
| Foreign `OnNaniStop` between `Show` and our script's start | `_active == false` → `HandleAutoStop` ignores it; subscription kept, waiting for our `OnNaniStart` (race guard) |
| `Hide()` with no active script | `PlayedScript == null` check — no-op |
| `Hide()` while a different script plays (story launch between Show and Hide) | `PlayedScript.Path != ScriptPath` check — no-op; the other script is left alone |
| The nani script finished on its own (ran out of commands) | `_active == true` → `OnNaniStop` fires → `HandleAutoStop` unsubscribes from both + calls `Hide()` (no-op at that point, but symmetrically closes the cycle) |
| Our script is playing when another one starts (@goto to an external script) | `OnNaniStop` fires with a new `PlayedScript.Path != ScriptPath` → HandleAutoStop unsubscribes + `Hide()` no-op |
| Repeated `Show` on the same instance | `-=` before `+=` in Show guards against double subscription |
| Project without `USING_NANINOVELL` | The package doesn't compile (define constraint) — story cards are simply not present |
