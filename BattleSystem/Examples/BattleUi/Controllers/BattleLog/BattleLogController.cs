using System;
using System.Collections.Generic;
using System.Linq;
using Vortex.BattleSystem.Examples.BattleUi.Config;
using Vortex.BattleSystem.Examples.BattleUi.Models;
using Vortex.BattleSystem.Examples.BattleUi.Models.BattleLog;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using Vortex.BattleSystem.Examples.Grammar;
using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.CharacterBattle;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.LocalizationSystem.Bus;
using Vortex.Core.SettingsSystem.Bus;
using BattleState = Vortex.BattleSystem.Examples.Battle.Model.Enums.BattleState;

namespace Vortex.BattleSystem.Examples.BattleUi.Controllers.BattleLog
{
    /// <summary>
    /// Журнал боя: события показа (<see cref="BattleShowBus"/>) → пункты (<see cref="Log"/>), сборка их текста по фразам из
    /// <see cref="BattleGrammarSettings"/> и пересборка при смене языка.
    /// <list type="bullet">
    /// <item>Пункт появляется, когда событие уже на экране: журнал не опережает ни удар, ни ход. Порядок пунктов — порядок
    /// показа.</item>
    /// <item>Применение: кто и что; по каждой цели — исход с числом за всё применение, её гибель и баффы. Возврат здоровья
    /// применившему — после первой цели.</item>
    /// <item>Итог боя — после конца последнего показа.</item>
    /// <item>Фраза помечена Ignore или не собралась — пункт хранится скрытым (Ignore — в отладочный лог по настройке
    /// «Battle Log Ignored», ошибка сборки — ошибкой в лог).</item>
    /// <item>Бой выключен или загружается новый — журнал пуст.</item>
    /// </list>
    /// </summary>
    internal static class BattleLogController
    {
        /// <summary>Журнал боя. Один экземпляр на всё время работы</summary>
        internal static BattleLogData Log { get; } = new();

        /// <summary>Пешки, гибель которых уже в журнале или случилась до него</summary>
        private static readonly HashSet<ExamplePawn> Fallen = new();

        /// <summary>Показ, применение которого уже в журнале</summary>
        private static AbilityShow _loggedShow;

        /// <summary>Здоровье, которое вернул себе применивший, ×100, — ждёт первой показанной цели; в журнале — 0</summary>
        private static long _waitingHeal;

        private static void OnStateChanged(BattleState previous, BattleState next)
        {
            switch (next)
            {
                case BattleState.Off:
                case BattleState.Loading:
                    Log.Clear();
                    Fallen.Clear();
                    _loggedShow = null;
                    break;
                case BattleState.Battle:
                    // Бой может прийти из сохранения, где кто-то уже пал
                    Fallen.UnionWith(BattleBus.Data.Index.All.Select(entry => entry.Pawn).Where(IsFallen));
                    Add(new BattleLogEntry { Type = BattleLogEntryType.BattleStart });
                    break;
                case BattleState.EndGame:
                    TryAddResult();
                    break;
            }
        }

        private static void OnTurnShown(ExamplePawn mover, TurnKind kind) => Add(new BattleLogEntry
        {
            Type = kind == TurnKind.Skip ? BattleLogEntryType.SkipTurn : BattleLogEntryType.TurnStart,
            Actor = mover
        });

        /// <summary>
        /// Применение — в журнал, один раз на показ. Начала атаки может не быть: тогда его пишет первая показанная цель
        /// </summary>
        private static void AddUse(AbilityShow show)
        {
            if (show == _loggedShow)
                return;
            _loggedShow = show;
            _waitingHeal = show.OwnHeal;
            Add(NewAbilityEntry(BattleLogEntryType.AbilityUsed, show,
                show.Targets.Select(target => target.Pawn).ToList()));
        }

        private static void OnTargetShown(AbilityShow show, AbilityShowTarget target)
        {
            AddUse(show);
            var entry = NewAbilityEntry(BattleLogEntryType.Hit, show, new[] { target.Pawn });
            entry.Outcome = target.Outcome;
            entry.IsCritical = target.IsCritical;
            entry.Value = Math.Abs(target.HealthChange) / FixedPoint.Scale;
            Add(entry);

            if (_waitingHeal < FixedPoint.Scale)
                return;
            var heal = NewAbilityEntry(BattleLogEntryType.TriggerHeal, show, new ExamplePawn[0]);
            heal.Value = _waitingHeal / FixedPoint.Scale;
            _waitingHeal = 0;
            Add(heal);
        }

        private static void OnHit(ExamplePawn pawn, PawnHit hit)
        {
            if (hit.BuffId != null)
                Add(new BattleLogEntry
                {
                    Type = BattleLogEntryType.BuffDamage,
                    Targets = new[] { pawn },
                    BuffId = hit.BuffId,
                    Value = hit.Value
                });
            CheckFallen(pawn);
        }

        private static void OnBuffChanged(ExamplePawn pawn, PawnBuffChange change) => Add(new BattleLogEntry
        {
            Type = change.Kind switch
            {
                PawnBuffChangeKind.Applied => BattleLogEntryType.BuffApplied,
                PawnBuffChangeKind.Rejected => BattleLogEntryType.BuffFailed,
                PawnBuffChangeKind.Dispelled => BattleLogEntryType.BuffDispelled,
                PawnBuffChangeKind.Expired => BattleLogEntryType.BuffExpired,
                _ => throw new ArgumentOutOfRangeException(nameof(change), change.Kind, "Неизвестное изменение баффа.")
            },
            Targets = new[] { pawn },
            BuffId = change.BuffId
        });

        /// <summary>Здоровье на экране могло измениться и без попадания: плата за способность, сверка с расчётом</summary>
        private static void OnShownChanged()
        {
            foreach (var entry in BattleBus.Data.Index.All)
                CheckFallen(entry.Pawn);
        }

        private static void CheckFallen(ExamplePawn pawn)
        {
            var isFallen = IsFallen(pawn);
            if (isFallen ? Fallen.Add(pawn) : Fallen.Remove(pawn))
                Add(new BattleLogEntry
                {
                    Type = isFallen ? BattleLogEntryType.Death : BattleLogEntryType.Revive,
                    Targets = new[] { pawn }
                });
        }

        private static bool IsFallen(ExamplePawn pawn) => BattleShowBus.GetShownHealth(pawn) <= 0;

        private static void OnShowing(bool isShowing) => TryAddResult();

        /// <summary>Итог боя, если бой закончен, последний показ окончен, а итога в журнале ещё нет</summary>
        private static void TryAddResult()
        {
            if (BattleBus.Data.State != BattleState.EndGame || BattleShowBus.IsShowing
                || Log.Entries[^1].Type == BattleLogEntryType.BattleResult)
                return;
            Add(new BattleLogEntry
            {
                Type = BattleLogEntryType.BattleResult,
                Result = BattleBus.Data.Winner == BattleSides.Player ? BattleOutcome.Win : BattleOutcome.Fail
            });
        }

        private static BattleLogEntry NewAbilityEntry(BattleLogEntryType type, AbilityShow show,
            IReadOnlyList<ExamplePawn> targets) => new()
        {
            Type = type,
            Actor = show.Caster,
            Targets = targets,
            AbilityId = show.AbilityId,
            AbilityKind = AbilityValuesCache.GetKind(AbilityLogicsBus.GetAbilities(show.Caster)
                .First(ability => ability.PresetId == show.AbilityId))
        };

        /// <summary>Выход из боя посреди показа закрывает показ: его остаток в журнал нового боя не попадает</summary>
        private static void Add(BattleLogEntry entry)
        {
            if (BattleBus.Data.State is BattleState.Off or BattleState.Loading)
                return;
            Build(entry);
            Log.AddEntry(entry);
        }

        private static void RebuildAll()
        {
            foreach (var entry in Log.Entries)
                Build(entry);
        }

        /// <summary>Сборка текста пункта по его данным на текущем языке</summary>
        private static void Build(BattleLogEntry entry)
        {
            var settings = BattleGrammar.Settings;
            var tag = entry.AbilityKind.ToString();
            var request = new PhraseRequest(entry.PhraseKey);
            if (entry.Actor != null)
                request.With(PhraseParam.OfText("Pawn.Name", GetName(settings, entry.Actor)));
            if (entry.Targets.Count > 0)
            {
                var names = entry.Targets.Select(target => GetName(settings, target)).ToList();
                request.With(PhraseParam.OfText("Target.Name", names[0]))
                    .With(PhraseParam.OfText("Targets", string.Join(", ", names)));
            }

            if (entry.AbilityId != null)
                request.With(PhraseParam.OfText("Ability.Name",
                    settings.GetAbilityName(Database.GetRecord<AbilityDefinition>(entry.AbilityId).Name), tag));
            if (entry.BuffId != null)
                request.With(PhraseParam.OfText("Buff.Name",
                    settings.GetBuffName(Database.GetRecord<BuffDefinition>(entry.BuffId).Name)));
            // Возврат здоровья — цветом лечения, хотя способность атакующая; урон от баффа — цветом атаки
            request.With(PhraseParam.OfText("Value", entry.Value.ToString(), entry.Type switch
            {
                BattleLogEntryType.TriggerHeal => nameof(AbilityKind.Heal),
                BattleLogEntryType.BuffDamage => nameof(AbilityKind.Attack),
                _ => tag
            }));

            var result = settings.LogPhrases.Build(request, out var text);
            entry.SetText(text, result != PhraseBuildResult.Ok);
            if (result == PhraseBuildResult.Ignored && Settings.Data().BattleLogIgnoredDebugMode)
                Debug.Log($"[Battle] Журнал: пункт «{entry.PhraseKey}» пропущен (Ignore)");
        }

        private static string GetName(BattleGrammarSettings settings, ExamplePawn pawn) =>
            settings.GetFighterName(CharacterParticipant.GetDefinition(pawn).Name);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart()
        {
            Log.Clear();
            Fallen.Clear();
            _loggedShow = null;
            Localization.OnLocalizationChanged -= RebuildAll;
        }

        /// <summary>Подписка — до загрузки сцены: журнал ведётся, даже если его панели на экране ещё нет</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AttachOnStart()
        {
            BattleBus.OnStateChanged += OnStateChanged;
            BattleShowBus.OnTurnShown += OnTurnShown;
            BattleShowBus.OnAttackStarted += AddUse;
            BattleShowBus.OnTargetShown += OnTargetShown;
            BattleShowBus.OnHit += OnHit;
            BattleShowBus.OnBuffChanged += OnBuffChanged;
            BattleShowBus.OnShownChanged += OnShownChanged;
            BattleShowBus.IsShowing.OnUpdate += OnShowing;
            Localization.OnLocalizationChanged += RebuildAll;
        }
    }
}
