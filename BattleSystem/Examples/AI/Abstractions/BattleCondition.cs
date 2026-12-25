using System;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Unity.ConditionsLogic.Model;

namespace Vortex.BattleSystem.Examples.AI.Abstractions
{
    /// <summary>
    /// Условие боя: отвечает о ходящей пешке и о составе идущего боя. Ставится в условия строки списка ИИ рядом с
    /// условиями квестов и истории.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Только для разовой проверки в ходе боя: подписок у условия нет, вне хода проверка — исключение. В списки
    /// квестов такие условия не ставят, хотя меню их показывает.</item>
    /// <item>Наследник: своё <c>[Serializable]</c> и <c>[Preserve]</c>, состояния не хранит, ничего не меняет. Перенос и
    /// переименование — только с <c>[MovedFrom]</c>.</item>
    /// </list>
    /// </remarks>
    [Serializable]
    public abstract partial class BattleCondition : UnityConditionLogic
    {
        /// <summary>Выполнено ли условие для пешки, которая сейчас ходит</summary>
        /// <exception cref="InvalidOperationException">Сейчас нет хода боя</exception>
        public sealed override bool Check() =>
            Check(BattleBus.CurrentTurn.Pawn ?? throw new InvalidOperationException(
                $"Условие боя {GetType().Name} проверено вне хода боя: ходящей пешки нет."));

        /// <summary>Подписок нет: условие проверяют один раз</summary>
        public sealed override void InitListeners()
        {
        }

        /// <summary>Подписок нет — снимать нечего</summary>
        public sealed override void DisposeListeners()
        {
        }

        /// <summary>Выполнено ли условие для этой пешки; без побочных эффектов</summary>
        /// <param name="pawn">Ходящая пешка</param>
        protected abstract bool Check(ExamplePawn pawn);
    }
}
