using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.CombatMath.Bus;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Controllers;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Снятие дебаффов: с каждой цели — заданное число случайных разных черт с признаком «дебафф»; их меньше или
    /// столько же — все, без броска.
    /// </summary>
    /// <remarks>
    /// Живость цели не проверяется: павших отсекает вид цели, если нужно. Отключённые дебаффы не находит. В пробе ничего
    /// не снимает — пишет событие с числом. Имя поля заморожено: на нём держатся данные пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class DispelDebuffs : SupportLogic, IAbilityValueSource
    {
        private const int MinCount = 1;

        [SerializeField, Min(MinCount), Tooltip("Сколько дебаффов снять с каждой цели; не меньше 1.")]
        private int count = MinCount;

        /// <summary>Описание снятия с текущим числом</summary>
        public override string Description => $"Поддержка: с цели снимается дебаффов — {count}, случайных; меньше — все.";

        /// <summary>Сколько дебаффов снимется</summary>
        private protected override string ForecastKey => ImpactNumberKeys.DispelCount;

        /// <summary>Число не меньше 1</summary>
        private protected override void CheckValues(List<ValueProblem> problems) =>
            LogicRequirementController.CheckRange(problems, nameof(count), "Число дебаффов", count, MinCount);

        /// <summary>Сколько дебаффов снимается с цели, если их хватает</summary>
        void IAbilityValueSource.CollectValues(TraitInstance ability, List<AbilityValue> values) =>
            AbilityValuesController.AddWhole(values, this, count);

        /// <summary>Сколько снимется с цели сейчас; снимать нечего — 0</summary>
        private protected override long? GetForecast(TraitInstance ability, ExamplePawn target) =>
            GetDispelCount(target);

        /// <summary>Снять дебаффы; в пробе — событие с шансом 100, а если снимать нечего, ничего</summary>
        private protected override void Support(ExamplePawn target, in CapsuleContext context)
        {
            if (ImpactWaveBus.IsPreview)
            {
                var dispelled = GetDispelCount(target);
                if (dispelled > 0)
                    CombatMathBus.WriteChanceEvent(context.Metadata, target, ForecastKey, 100, null, dispelled);
                return;
            }

            foreach (var debuff in RandomPickController.PickDistinct(RecoveryTargetController.GetDebuffs(target), count,
                         RandomPickController.RollPick))
                if (debuff.DetachTrait() == null)
                    throw new InvalidOperationException($"{debuff}: снятие отклонено — причина в логе.");
        }

        private int GetDispelCount(ExamplePawn target) =>
            Math.Min(count, RecoveryTargetController.GetDebuffs(target).Count);
    }
}
