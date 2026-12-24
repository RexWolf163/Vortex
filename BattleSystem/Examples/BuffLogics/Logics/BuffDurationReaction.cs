using System;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.BuffLogics.Controllers;
using Vortex.BattleSystem.Examples.BuffLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Реакция «срок идёт»: на волну конца хода носителя или на полученный им удар ставит баффу дочерний кадр «остаток
    /// баффа». Уменьшает остаток <see cref="BuffDuration"/> того же баффа.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Вид кадра в списке — один, и он соответствует единице срока: конец хода или удар. Расхождение —
    /// исключение.</item>
    /// <item>Удар считается полученным, если снял носителю здоровье: уклонение и удар без урона срок не тратят.</item>
    /// <item>Погашенному баффу и погибшему носителю реакция не отвечает: баффы погибшего гасит общая служба боя.</item>
    /// <item>Срок в ударах и ответный удар держать в разных чертах. Если бафф сам бьёт в ответ, удар, пришедший
    /// ответом на его ответ, срок не потратит: автор кадра не реагирует на то, что сам вызвал.</item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class BuffDurationReaction : BuffReaction
    {
        /// <summary>Описание реакции</summary>
        public override string Description => "Конец хода носителя или полученный удар — срок баффа меньше на 1.";

        /// <summary>Поставить кадр «остаток баффа», если это конец хода носителя или удар снял ему здоровье</summary>
        /// <param name="context">Вход реакции основы</param>
        /// <param name="own">Свой бафф</param>
        /// <param name="owner">Его носитель</param>
        /// <exception cref="InvalidOperationException">
        /// У баффа не одна логика срока, вид кадра не соответствует единице срока, или основа отклонила дочерний кадр
        /// </exception>
        private protected override void RespondForOwner(in ReactionContext context, TraitInstance own,
            ExamplePawn owner)
        {
            var kind = GetFrameKind(GetUnit(own));
            if (!string.Equals(context.Metadata.CallKind, kind, StringComparison.Ordinal))
                throw new InvalidOperationException(
                    $"{own}: реакция срока отвечает на «{context.Metadata.CallKind}», а срок меряется по «{kind}».");
            if (kind == ExampleCallKinds.Hit && owner.GetParameter(ExampleParameterKeys.Hp).Value.Accumulator >= 0)
                return;

            BuffFrameController.Place(in context, own, ExampleCallKinds.BuffRemaining, BuffRemainingOrder.Decrease);
        }

        /// <summary>Кадр, который тратит единицу срока</summary>
        /// <param name="unit">Единица срока</param>
        /// <exception cref="ArgumentOutOfRangeException">Единица неизвестна</exception>
        internal static string GetFrameKind(BuffDurationUnit unit) => unit switch
        {
            BuffDurationUnit.OwnerTurns => ExampleCallKinds.TurnEnd,
            BuffDurationUnit.HitsTaken => ExampleCallKinds.Hit,
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Неизвестная единица срока баффа.")
        };

        /// <summary>Единица срока — из логики срока этого баффа</summary>
        private static BuffDurationUnit GetUnit(TraitInstance buff) =>
            BuffStateController.FindRemainingLogic(buff) is BuffDuration duration
                ? duration.Unit
                : throw new InvalidOperationException(
                    $"{buff}: на кадр «остаток баффа» должна отвечать логика срока ({nameof(BuffDuration)}).");
    }
}
