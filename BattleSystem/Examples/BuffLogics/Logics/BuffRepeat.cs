using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.BuffLogics.Controllers;
using Vortex.BattleSystem.Examples.BuffLogics.Model;
using Vortex.BattleSystem.Examples.LogicBase.Logics;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Abstractions;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Повторное наложение: из двух баффов одного пресета остаётся один. Новый не слабее — старый гаснет с причиной
    /// «заменён», новый слабее — отклоняется, старый не меняется.
    /// </summary>
    /// <remarks>
    /// Стоит в списке сверки новичка. Сила к этому моменту новым баффом уже записана. Равные силы, в том числе нулевые, —
    /// замена: срок начинается заново. Отклонённый логикой срока новичок старый бафф не трогает: остатка у него нет.
    /// Новичка вправе отклонить и другая черта, в том числе позже этой реакции, поэтому старый гаснет не сразу, а в
    /// дочернем кадре: <see cref="BuffDuration"/> гасит его, только если новичок не отклонён.
    /// <para>Отключённый бафф новичков не сверяет: наложенный при нём второй ляжет рядом, и после включения первого
    /// действуют оба — до следующего наложения или конца срока.</para>
    /// </remarks>
    [Serializable, Preserve]
    public sealed class BuffRepeat : StackingStrategy, IFieldKeyUser
    {
        private static readonly string[] FieldKeys = { BuffFieldKeys.Remaining, BuffFieldKeys.Strength };

        /// <summary>Источник — любой</summary>
        public override Type SourceType => null;

        /// <summary>Цели — любые</summary>
        public override Type TargetType => null;

        /// <summary>Описание правила</summary>
        public override string Description => "Повторное наложение: не слабее — заменяет, слабее — отклоняется.";

        /// <summary>Поля остатка и силы: по ним сравниваются старый и новый бафф</summary>
        public IReadOnlyCollection<string> RequiredFieldKeys => FieldKeys;

        /// <summary>Сравнить нового со старым: погасить старый или отклонить новый</summary>
        /// <param name="context">Вход реакции основы</param>
        /// <param name="newcomer">Новый бафф</param>
        /// <param name="own">Старый — свой — бафф</param>
        /// <exception cref="InvalidOperationException">Основа отклонила дочерний кадр или отказ в наложении</exception>
        protected override void Decide(in ReactionContext context, TraitInstance newcomer, TraitInstance own)
        {
            if (!string.Equals(newcomer.PresetId, own.PresetId, StringComparison.Ordinal) ||
                BuffStateController.IsExtinguished(own) || BuffStateController.IsExtinguished(newcomer))
                return;

            if (newcomer.GetValue(BuffFieldKeys.Strength) < own.GetValue(BuffFieldKeys.Strength))
            {
                NewcomerRejectionController.Reject(context.Metadata, newcomer, $"слабее действующего {own}");
                return;
            }

            BuffFrameController.Place(in context, own, ExampleCallKinds.BuffRemaining,
                BuffRemainingOrder.Extinguish(ExampleRemovalReasons.Replaced));
        }
    }
}
