using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Вид цели, состав которого выбирает случай: кого можно взять, отвечает <see cref="TargetKind.Resolve"/>, кого
    /// взяли — <see cref="Pick"/>. Требования к наследнику — те же, что у <see cref="TargetKind"/>.
    /// </summary>
    [Serializable]
    public abstract class RandomTargetKind : TargetKind
    {
        /// <summary>Конструктор наследника</summary>
        protected RandomTargetKind()
        {
        }

        /// <summary>Состав выбирает случай</summary>
        public sealed override TargetChoice Choice => TargetChoice.Random;

        /// <summary>Взять цели из подходящих</summary>
        /// <param name="candidates">Ответ <see cref="TargetKind.Resolve"/>; список не меняется</param>
        /// <param name="pick">
        /// Случайный номер: вход — число вариантов от 1 до 255, ответ — от 0 до «вариантов минус 1». Вызывают, только
        /// когда подходящих больше, чем нужно. От ответов зависит, кого взять, но не сколько: число целей случай не
        /// меняет. Номер может повторяться, а вне броска боя он всегда 0: взятую пешку убирают из вариантов, а не
        /// повторяют вопрос. Слишком много вопросов за один подбор — исключение
        /// </param>
        /// <returns>Часть подходящих без повторов или все; подходящих нет — пустой список</returns>
        protected internal abstract IReadOnlyList<ExamplePawn> Pick(IReadOnlyList<ExamplePawn> candidates,
            Func<int, int> pick);
    }
}
