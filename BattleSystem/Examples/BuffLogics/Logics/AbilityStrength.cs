using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.BuffLogics.Controllers;
using Vortex.BattleSystem.Examples.BuffLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Abstractions;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Сила из способности: при наложении записывает баффу силу из данных, которые передала наложившая способность. В
    /// какую сторону сила действует, решает логика действия.
    /// </summary>
    /// <remarks>Пишет силу один раз. Вместе с <see cref="Bleeding"/> не ставится: тот пишет силу сам.</remarks>
    [Serializable, Preserve]
    public sealed partial class AbilityStrength : SlotLogic, IFieldKeyUser, IBuffStrengthUser
    {
        private static readonly string[] FieldKeys = { BuffFieldKeys.Strength };

        /// <summary>Источник — любой: сила лежит в данных баффа</summary>
        public override Type SourceType => null;

        /// <summary>Цель — пешка образца: носитель баффа</summary>
        public override Type TargetType => typeof(ExamplePawn);

        /// <summary>Описание логики</summary>
        public override string Description => "Сила баффа — та, что задана в способности.";

        /// <summary>Поле силы</summary>
        public IReadOnlyCollection<string> RequiredFieldKeys => FieldKeys;

        /// <summary>Записать силу; носитель погиб — ничего: наложение отклоняет логика срока</summary>
        /// <param name="context">Вход капсулы наложения; исполнитель кадра — бафф, цель — его носитель</param>
        /// <exception cref="InvalidOperationException">
        /// Данных баффа нет, сила не больше 0, или основа отклонила запись
        /// </exception>
        /// <exception cref="NotSupportedException">Вид обращения логике не подходит</exception>
        protected override void ExecuteCapsule(in CapsuleContext context)
        {
            var buff = (TraitInstance)context.Metadata.Executor;
            if (context.Metadata.CallKind != CallKinds.Apply)
                throw new NotSupportedException(
                    $"{buff}: сила из способности не отвечает на вид обращения «{context.Metadata.CallKind}».");
            if (((ExamplePawn)context.Target).IsDead())
                return;

            var strength = PlacementDataReader.GetBuffData(context.Metadata, buff).Strength;
            BuffStateController.SetStrength(buff, strength * FixedPoint.Scale, in context);
        }
    }
}
