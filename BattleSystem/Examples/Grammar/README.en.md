# Grammar (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.Grammar`
**Assembly:** `ru.vortex.battle.examples.grammar`
**Platform:** Unity (project layer sample)
**Status:** sample

---

## Purpose

Builds phrases from templates: a translated string with slots and the values for those slots. Battle log records and buff descriptions are built this way: the word order is set by the translation, not by code.

Features:

- **Template** — the translation of a localization key with slots like `{Pawn.Name}`
- **Substitutions** — a localization key, a number, ready text or a list of keys
- **Colour by tag** — substitutions of one type get the same colour, set in the template set
- **Silent phrases** — a phrase can be marked `Ignore`: there is no text, and it is not an error

Outside the package:

- Which phrases exist and which slots they have — decided by whoever builds the request
- Where the template set is stored — in an asset of its own package
- Rebuilding the text on a language change — up to the view

---

## Dependencies

- `ru.vortex.localization` — key translation
- `ru.vortex.system`

The assembly compiles only with the `USING_VORTEX_EXAMPLES_BATTLE` and `USING_VORTEX_BATTLE_IMPACTS` defines.

---

## Usage

An asset holds the template set:

```csharp
[SerializeField] private PhraseTemplates templates = new();
```

Building a phrase:

```csharp
var request = new PhraseRequest("hit")
    .With(PhraseParam.OfKey("Pawn.Name", nameKey, "pawn"))      // a key is translated on build; the tag sets the colour
    .With(PhraseParam.OfNumber("Damage", 25, "damage"));

if (templates.Build(request, out var text) == PhraseBuildResult.Ok)
    label.text = text;
```

The template behind the `hit` phrase: `{Pawn.Name} takes {Damage} damage`.

---

## Architecture

```
PhraseTemplates    — a phrase set: templates, colours by tag, the list separator; Build makes the text
PhraseTemplate     — a phrase key → the localization key of the template, the Ignore flag
TagColor           — the colour of substitutions with one tag
PhraseRequest      — what to say: the phrase key and substitutions
PhraseParam        — one substitution: slot, value, tag
PhraseBuildResult  — Ok, Ignored, Error
```

---

## Contract

- Building is a pure operation: the same request in the same language gives the same text.
- Do not store the request. Store the data it was built from: on a language change the request is built anew.
- A slot name is compared as a whole, case-sensitive. A substitution with the same slot replaces the previous one; an extra substitution does no harm.
- A list of keys: each one is translated, with the separator of the set between them; no separator key — ", ".
- A tag without a colour in the set and an empty tag give a substitution without a colour. The colour is written as a `<color>` tag.

| Answer | When | Text |
|---|---|---|
| `Ok` | the phrase is built | yes |
| `Ignored` | the phrase is marked `Ignore` | no, nothing in the log |
| `Error` | the phrase is not in the set; the template key is empty without `Ignore`; the template has no translation; a slot got no substitution | no, the reason is in the log |

---

## Edge cases

| Situation | Behaviour |
|---|---|
| A phrase key is repeated in the set | the first row works |
| An empty key in a substitution | an empty string |
| The list of keys is `null` | an empty string |
| Several slots of the template have no substitution | the log names the first one |
