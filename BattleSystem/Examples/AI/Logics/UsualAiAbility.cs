using System.Collections.Generic;
using System.Linq;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.AI.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AI.Logics
{
    /// <summary>
    /// Способность глазами обычного ИИ — на одно решение: бьёт ли она, кого для неё выбирают и есть ли место её баффам.
    /// </summary>
    internal sealed class UsualAiAbility
    {
        private readonly List<ImpactNumber> _buffs;

        private UsualAiAbility(AbilityForecast forecast, AiSituation situation)
        {
            Forecast = forecast;
            IsHit = forecast.Numbers.Any(number => number.Key == ImpactNumberKeys.HitCount);
            _buffs = forecast.Numbers.Where(number => number.BuffId != null).ToList();
            foreach (var selection in forecast.SelectableTargets)
                if (situation.Enemies.Contains(selection.Pawns[0]))
                    Enemies = selection.Pawns;
                else
                    Allies = selection.Pawns;
        }

        /// <summary>Предрасчёт способности</summary>
        internal AbilityForecast Forecast { get; }

        /// <summary>Наносит удары</summary>
        internal bool IsHit { get; }

        /// <summary>Накладывает баффы или дебаффы</summary>
        internal bool HasBuffs => _buffs.Count > 0;

        /// <summary>Кого из своих можно выбрать; null — своего не выбирают</summary>
        internal IReadOnlyList<ExamplePawn> Allies { get; }

        /// <summary>Кого из врагов можно выбрать; null — врага не выбирают</summary>
        internal IReadOnlyList<ExamplePawn> Enemies { get; }

        /// <summary>
        /// Способности, которые можно применить, от дорогой к дешёвой; при равной цене — по порядку у пешки. Выбирать цель
        /// нужно, а некого, — не входит
        /// </summary>
        /// <param name="situation">Обстановка</param>
        internal static List<UsualAiAbility> Collect(AiSituation situation) => situation.Forecasts
            .Where(forecast => forecast.Answer.IsAllowed &&
                               forecast.SelectableTargets.All(selection => selection.Pawns.Count > 0))
            .OrderByDescending(forecast => GetPrice(forecast.Answer))
            .Select(forecast => new UsualAiAbility(forecast, situation)).ToList();

        /// <summary>Цена: мана и здоровье вместе, целые единицы. Заряды ценой не считаются</summary>
        /// <param name="answer">Ответ предрасчёта или пробы</param>
        internal static long GetPrice(AvailabilityAnswer answer) => answer.Lines
            .Where(line => line.Resource == ExampleParameterKeys.Mana || line.Resource == ExampleParameterKeys.Hp)
            .Sum(line => line.Total);

        /// <summary>Набор целей из своего и врага; null — не выбирают</summary>
        /// <param name="ally">Свой</param>
        /// <param name="enemy">Враг</param>
        internal static IReadOnlyList<ExamplePawn> Select(ExamplePawn ally, ExamplePawn enemy) =>
            new[] { ally, enemy }.Where(pawn => pawn != null).ToList();

        /// <summary>
        /// Есть ли баффам место: хотя бы один — из безусловных или ложится на цель, где его ещё нет. Баффов нет — место
        /// есть
        /// </summary>
        /// <param name="targets">Выбранные цели</param>
        /// <param name="repeated">Безусловные баффы</param>
        internal bool HasPlace(IReadOnlyList<ExamplePawn> targets, List<string> repeated) =>
            !HasBuffs || _buffs.Any(buff => IsStruck(buff, targets) &&
                                            (repeated.Contains(buff.BuffId) || !HasBuff(buff.Target, buff.BuffId)));

        /// <summary>
        /// Проба что-то изменила: есть событие с шансом, задета другая пешка или ходящей прибавилось здоровья или маны.
        /// Одна только оплата действием не считается
        /// </summary>
        /// <param name="trial">Проба</param>
        internal static bool HasEffect(AbilityTrial trial) => trial.Events.Count > 0 || trial.Pawns.Any(row =>
            !ReferenceEquals(row.Pawn, trial.Ability.Owner) || row.HealthChange > 0 || row.ManaChange > 0);

        /// <summary>Бафф ляжет на эту пешку: её выбрали, или вид цели бьёт без выбора</summary>
        private bool IsStruck(ImpactNumber buff, IReadOnlyList<ExamplePawn> targets) =>
            !Forecast.SelectableTargets.Any(selection => selection.Kinds.Contains(buff.Kind)) ||
            targets.Contains(buff.Target);

        private static bool HasBuff(ExamplePawn pawn, string buffId) => pawn.Carriers.Any(entry =>
            entry.Carrier is TraitInstance trait && trait.PresetId == buffId);
    }
}
