using System;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.BuffLogics.Logics;
using Vortex.BattleSystem.Examples.BuffLogics.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Bus;

namespace Vortex.BattleSystem.Examples.BuffLogics.Controllers
{
    /// <summary>
    /// Постановка дочернего кадра баффа на его же носителя. Какой кадр ставить и когда, решает реакция.
    /// </summary>
    internal static class BuffFrameController
    {
        /// <summary>Поставить дочерний кадр: исполнитель — бафф, цель — его носитель</summary>
        /// <param name="context">Вход реакции, которая ставит кадр</param>
        /// <param name="buff">Бафф — хозяин реакции</param>
        /// <param name="callKind">Вид обращения кадра</param>
        /// <param name="data">Данные кадра; null — без данных</param>
        /// <exception cref="InvalidOperationException">Основа отклонила кадр</exception>
        internal static void Place(in ReactionContext context, TraitInstance buff, string callKind, object data)
        {
            if (!ChildFrameController.RequestChildFrame(in context, buff, callKind, new[] { buff.Owner }, data))
                throw new InvalidOperationException($"{buff}: основа отклонила дочерний кадр «{callKind}».");
        }

        /// <summary>Поставить кадр «остаток баффа», который уменьшит срок на 1</summary>
        /// <param name="context">Вход реакции, которая ставит кадр</param>
        /// <param name="buff">Бафф — хозяин реакции</param>
        /// <param name="duration">Срок этого баффа</param>
        /// <exception cref="InvalidOperationException">Основа отклонила кадр</exception>
        internal static void PlaceDecrease(in ReactionContext context, TraitInstance buff, BuffDuration duration) =>
            Place(in context, buff, ExampleCallKinds.BuffRemaining, BuffRemainingOrder.Decrease(duration));

        /// <summary>
        /// Логика баффа сработала: уменьшить счётчик срабатываний, который стоит над ней. Счётчика нет или он стоит над
        /// другой логикой — ничего. Кадр самого эффекта ставят раньше
        /// </summary>
        /// <typeparam name="TLogic">Сработавшая логика</typeparam>
        /// <param name="context">Вход реакции, которая исполнила эффект</param>
        /// <param name="buff">Бафф — хозяин реакции</param>
        /// <exception cref="InvalidOperationException">Основа отклонила кадр</exception>
        internal static void PlaceTriggered<TLogic>(in ReactionContext context, TraitInstance buff)
            where TLogic : SlotLogic, ITriggeredLogic
        {
            var behaviour = Database.GetRecord<BuffDefinition>(buff.PresetId).Behaviour.Slots;
            foreach (var duration in BuffStateController.GetDurations(buff))
                if (duration is TriggersDuration counter &&
                    AbilityLogicsBus.GetGoverned(behaviour, counter) is TLogic { HasTriggers: true })
                    PlaceDecrease(in context, buff, duration);
        }
    }
}
