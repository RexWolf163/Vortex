using System;
using System.Linq;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.BuffLogics.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Реакция «срок идёт»: на волну начала или конца хода носителя или на полученный им урон ставит баффу дочерний кадр
    /// «остаток баффа». Уменьшает остаток <see cref="BuffDuration"/> того же баффа.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Виды кадра в списке называет срок: конец хода у <see cref="TurnsDuration"/>, начало хода у
    /// <see cref="TurnStartsDuration"/>, удар и периодический урон у <see cref="HitsDuration"/>. Кадр другого вида —
    /// исключение. Баффу только с <see cref="TriggersDuration"/> эта реакция не нужна: о срабатывании говорит реакция
    /// эффекта.</item>
    /// <item>Урон считается полученным, если снял носителю здоровье: уклонение и удар без урона срок не тратят.</item>
    /// <item>Погашенному баффу и погибшему носителю реакция не отвечает: баффы погибшего гасит общая служба боя.</item>
    /// <item>Срок в получениях урона и ответный удар держать в разных чертах. Если бафф сам бьёт в ответ, удар, пришедший
    /// ответом на его ответ, срок не потратит: автор кадра не реагирует на то, что сам вызвал. По той же причине
    /// кровотечению нужен срок в ходах или срабатываниях: свой урон срок в получениях урона не тратит.</item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class BuffDurationReaction : BuffReaction
    {
        /// <summary>Описание реакции</summary>
        public override string Description =>
            "Начало или конец хода носителя либо полученный урон — срок баффа меньше на 1.";

        /// <summary>
        /// Поставить кадр «остаток баффа», если это начало или конец хода носителя или урон снял ему здоровье
        /// </summary>
        /// <param name="context">Вход реакции основы</param>
        /// <param name="own">Свой бафф</param>
        /// <param name="owner">Его носитель</param>
        /// <exception cref="InvalidOperationException">
        /// Ни один срок баффа не меряется этим видом кадра, или основа отклонила дочерний кадр
        /// </exception>
        private protected override void RespondForOwner(in ReactionContext context, TraitInstance own,
            ExamplePawn owner)
        {
            var duration = GetDuration(own, context.Metadata.CallKind);
            if (duration.NeedsHealthLoss && owner.GetParameter(ExampleParameterKeys.Hp).Value.Accumulator >= 0)
                return;

            BuffFrameController.PlaceDecrease(in context, own, duration);
        }

        /// <summary>Срок этого баффа, который меряется таким кадром</summary>
        private static BuffDuration GetDuration(TraitInstance buff, string callKind) =>
            BuffStateController.GetDurations(buff).FirstOrDefault(duration => duration.FrameKinds.Contains(callKind)) ??
            throw new InvalidOperationException(
                $"{buff}: реакция срока отвечает на «{callKind}», а ни один срок баффа по этому кадру не меряется.");
    }
}
