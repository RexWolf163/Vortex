# Vocabulary (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.Vocabulary`
**Assembly:** `ru.vortex.battle.examples.vocabulary`
**Platform:** any (no dependencies)
**Status:** sample

> The vocabulary of the battle sample packages. The public surface may change: sample packages add their terms here as they appear.

---

## Purpose

The shared vocabulary of the battle sample — keys and markers that one system writes and others read: the pawn, the battle, trait logics, the turn queue. There is no logic here — only string keys and member-less marker interfaces.

Contents:

- **Pawn parameter keys** (`ExampleParameterKeys`) — parameter map rows: `hp`, `hp.max`, `mana`, `mana.max`, `attack`, `ability`, `luck`, `speed`, `countdown`
- **Flag modifier keys** (`ExampleModifierKeys`) — flags without a row in the parameter map: `action.blocked` (the pawn cannot choose actions), `trait.debuff` (debuff removal removes the trait), `pawn.shield` (a shield holds), `pawn.boss` (execution does not work), `mana.regen.blocked` (mana is not restored per turn)
- **Call kinds** (`ExampleCallKinds`) — open kinds of the sample mechanics: hit and "after hit", time advance, countdown setting, turn start and end, mana regeneration per turn, ability steps — forecast, payment, support, finish, recharge; buff remaining, periodic damage, characteristic recalculation
- **Frame journal tags** (`ExampleJournalTags`) — records exchanged by abilities and traits: the price and its shifts, a ban, the availability answer, random targets, the forecast (`ability.*`), hit power, crit and outcomes (`hit.*`), an event with a chance in a probe (`chance.event`)
- **Trait removal reasons** (`ExampleRemovalReasons`) — why a buff ended: `example.removal.expired` (its duration ran out), `example.removal.replaced` (a new one took its place), `example.removal.owner-death` (its owner died)
- **Roster phases** (`ExampleRosterPhases`) — the phase the battle gives the base: "birth" and "battle"
- **Impersonal source marker** (`IImpersonalSource`) — the source pawn of a wave that is not tied to a specific pawn

Outside the package:

- The meaning and handling of keys — the packages that write and read them
- The call kind catalogue and the tag dictionary — the base settings (`BattleSystemImpactRulesSettings`)

---

## Dependencies

None. The assembly compiles only with the `USING_VORTEX_EXAMPLES_BATTLE` (the **Battle Examples** toggle, ExampleCode section in SDK Settings) and `USING_VORTEX_BATTLE_IMPACTS` (the **Battle Impacts** toggle) define symbols.

---

## Usage

Keys are constants for maps, presets and checks:

```csharp
var hp = pawn.GetParameter(ExampleParameterKeys.Hp);
var isBattle = ExampleRosterPhases.Battle.Equals(roster.Phase);   // the phase is object: compare with Equals
```

The impersonal source marker — a check in a logic before any action on the source:

```csharp
protected override void ExecuteReaction(in ReactionContext context)
{
    if (context.Source is IImpersonalSource)
        return;                     // a battle world wave: there is no source pawn
    // counterattack, healing the source, Pawn predicates…
}
```

---

## Contract

- Key values are stored in presets and logic data: do not change them. Sample packages add new keys and markers.
- Keys are compared ordinally (`Ordinal`). The roster phase is opaque to the base (`object`) — compare with `Equals`, not `==`.
- Every kind in `ExampleCallKinds` must be a row in the base settings kind catalogue — logic presets pick kinds from there. Every tag in `ExampleJournalTags` must be a row in the tag catalogue of the same settings. The **Battle** data check ([DataTests](../DataTests/README.en.md)) shows whether both catalogues are complete; the catalogues are not read in battle.
- Priorities required by the tags: price shifts and bans are written by a reaction strictly above 400; hit damage may be changed strictly above 200, `hit.dealt` is read strictly below. Hit outcomes and contributions are written only by the ability itself.
- A removal reason is passed as the data of the removal root; the battle log and views read it. Reasons have no catalogue. A removal without a reason (`null`) is allowed: the reason is not named.
- Flag modifier keys do not match parameter keys — otherwise the flag becomes a contribution to the parameter.
- `IImpersonalSource` is implemented by the battle's service pawn — the Observer. Impersonality is a property of the source, not of the frame: the marker is visible in any frame where this pawn is the source, child frames included. A logic does not apply source actions to such a source: hitting, healing, predicates and casting to the fighting pawn type.

---

## Limitations

- The vocabulary has no logic: the rules for using keys belong to the consumer packages.
- A term enters the vocabulary when one system writes it and another reads it.
