using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BuffLogics.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Гашение при гибели: в кадре «остаток баффа» от Наблюдателя гасит все действующие баффы погибшей пешки с причиной
    /// «смерть носителя». Служебная логика пакета: в слот-списки не входит, один общий экземпляр.
    /// </summary>
    /// <remarks>
    /// Кадр ставит <see cref="OwnerDeathReaction"/>. Черты без остатка не трогает. Призрака и отключённый бафф
    /// пропускает: призрак погаснет, когда начнёт действовать, отключённый — когда его включат.
    /// </remarks>
    internal sealed class OwnerDeathLogic : SlotLogic
    {
        /// <summary>Общий экземпляр</summary>
        internal static readonly OwnerDeathLogic Instance = new();

        private OwnerDeathLogic()
        {
        }

        /// <inheritdoc />
        public override Type SourceType => null;

        /// <inheritdoc />
        public override Type TargetType => typeof(ExamplePawn);

        /// <inheritdoc />
        public override string Description => "Погасить баффы погибшего (служебная логика баффов).";

        /// <summary>У пешки есть что гасить: хотя бы один действующий непогашенный бафф</summary>
        /// <param name="pawn">Пешка</param>
        internal static bool HasActiveBuffs(ExamplePawn pawn)
        {
            foreach (var entry in pawn.Carriers)
                if (IsActiveBuff(entry))
                    return true;
            return false;
        }

        /// <summary>Погасить действующие баффы, если пешка к этому кадру всё ещё погибшая</summary>
        /// <param name="context">Вход капсулы; цель — погибшая пешка</param>
        /// <exception cref="InvalidOperationException">Основа отклонила запись или снятие</exception>
        protected override void ExecuteCapsule(in CapsuleContext context)
        {
            var pawn = (ExamplePawn)context.Target;
            if (!pawn.IsDead())
                return;
            // Копия: под перебором ставятся снятия, а перебирать живой набор носителей при командах пешки нельзя
            foreach (var entry in new List<CarrierEntry>(pawn.Carriers))
                if (IsActiveBuff(entry))
                    BuffStateController.Extinguish((TraitInstance)entry.Carrier, ExampleRemovalReasons.OwnerDeath,
                        in context);
        }

        private static bool IsActiveBuff(CarrierEntry entry) =>
            entry.Status == CarrierStatus.Active && entry.Carrier is TraitInstance trait &&
            BuffStateController.IsUnextinguishedBuff(trait);
    }
}
