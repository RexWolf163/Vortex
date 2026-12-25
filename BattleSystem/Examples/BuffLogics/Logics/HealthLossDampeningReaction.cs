using System;
using System.Linq;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.BuffLogics.Controllers;
using Vortex.BattleSystem.Examples.CombatMath.Bus;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Controllers;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Реакция «потеря здоровья меньше»: если кадр снижает здоровье носителя, один раз за кадр проверяет шанс и уменьшает
    /// потерю. Долю задаёт <see cref="HealthLossDampening"/> того же баффа, шанс — условие над ней.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Причина потери не важна: удар, кровотечение, добивание, плата здоровьем за способность. Виды кадра оставляют
    /// пустыми; выбранные виды сужают список причин.</item>
    /// <item>Урезание здоровья до снизившегося максимума — не потеря: погасить его значило бы оставить здоровье выше
    /// максимума.</item>
    /// <item>Смертельную потерю гасит тоже: носитель может выжить. Логики способности, которые в том же кадре стоят после
    /// добивания, уже сочли его погибшим: бафф «за удар» спасённый не получит.</item>
    /// <item>Приоритет — выше итога удара и службы гибели: они должны увидеть уже уменьшенную потерю.</item>
    /// <item>В пробе при шансе меньше 100 потеря остаётся полной, а в журнал кадра пишется событие с шансом.</item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve]
    public sealed class HealthLossDampeningReaction : BuffReaction
    {
        /// <summary>Описание реакции</summary>
        public override string Description => "Здоровье носителя снижается — потеря меньше.";

        /// <summary>Отвечает и на смертельную потерю</summary>
        private protected override bool AnswersFatalFrame => true;

        /// <summary>Уменьшить потерю здоровья и засчитать срабатывание, если потеря есть и шанс сработал</summary>
        /// <param name="context">Вход реакции основы</param>
        /// <param name="own">Свой бафф</param>
        /// <param name="owner">Его носитель</param>
        /// <exception cref="InvalidOperationException">
        /// Гашения в баффе нет, условие над ним стоит неверно, или основа отклонила запись либо дочерний кадр
        /// </exception>
        private protected override void RespondForOwner(in ReactionContext context, TraitInstance own,
            ExamplePawn owner)
        {
            var health = owner.GetParameter(ExampleParameterKeys.Hp).Value;
            if (health.Accumulator >= 0 || context.Metadata.CallKind == ExampleCallKinds.CharacteristicRecalc)
                return;

            var behaviour = Database.GetRecord<BuffDefinition>(own.PresetId).Behaviour.Slots;
            var dampening = behaviour.OfType<HealthLossDampening>().FirstOrDefault() ??
                            throw new InvalidOperationException(
                                $"{own}: реакции нужна логика {nameof(HealthLossDampening)} в поведении баффа.");
            var chance = AbilityLogicsBus.GetConditions(behaviour, dampening).ChancePercent;
            if (!CombatMathBus.RollChance(context.Metadata, owner, HealthLossDampening.ChanceKey, chance))
                return;
            if (!health.SetAccumulator(dampening.Dampen(health.Accumulator), context.Signature))
                throw new InvalidOperationException($"{own}: основа отклонила уменьшенную потерю здоровья.");
            BuffFrameController.PlaceTriggered<HealthLossDampening>(in context, own);
        }
    }
}
