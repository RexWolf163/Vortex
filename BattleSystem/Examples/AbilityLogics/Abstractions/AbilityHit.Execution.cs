using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Общий ход удара: в кадре удара — ударить свою цель, в запросе предрасчёта — назвать числа по целям, для показа —
    /// урон без цели.
    /// </summary>
    public abstract partial class AbilityHit : IAbilityValueSource
    {
        /// <summary>Урон каждого удара</summary>
        void IAbilityValueSource.CollectValues(TraitInstance ability, List<AbilityValue> values) =>
            HitController.CollectValues(this, ability, values);

        /// <summary>Источник — пешка образца</summary>
        public sealed override Type SourceType => typeof(ExamplePawn);

        /// <summary>Цель — пешка образца</summary>
        public sealed override Type TargetType => typeof(ExamplePawn);

        /// <summary>
        /// Шаг удара по виду кадра. Чужую цель и павшую до удара пропускает без записей; при запуске в кадре предрасчёта
        /// только сверяет параметры урона: оплата идёт после этого кадра
        /// </summary>
        /// <param name="context">Вход капсулы</param>
        /// <exception cref="ArgumentException">Параметры урона недопустимы</exception>
        /// <exception cref="InvalidOperationException">
        /// Способность собрана неверно, нет данных шага, параметров урона нет, типа урона нет в настройках, доля урона
        /// меньше 0, или основа отклонила запись
        /// </exception>
        /// <exception cref="NotSupportedException">Вид обращения удару не подходит</exception>
        protected sealed override void ExecuteCapsule(in CapsuleContext context)
        {
            var ability = AbilitySlotsController.GetExecutor(context.Metadata);
            switch (context.Metadata.CallKind)
            {
                case ExampleCallKinds.Hit:
                    var target = (ExamplePawn)context.Target;
                    var targets = AbilityJournal.GetPlacementData<StepData>(context.Metadata).Targets;
                    if (HitController.IsStruck(this, targets, target))
                        HitController.Strike(this, ability, target, context);
                    break;
                case ExampleCallKinds.AbilityForecast:
                    var data = AbilityJournal.GetPlacementData<ForecastData>(context.Metadata);
                    if (data.IsLaunch)
                        HitController.CheckMeasure(this, ability);
                    else
                        HitController.WriteForecast(this, ability, data.Targets, context.Metadata);
                    break;
                default:
                    throw new NotSupportedException(
                        $"Удар {GetType().Name} не отвечает на вид обращения «{context.Metadata.CallKind}».");
            }
        }
    }
}
