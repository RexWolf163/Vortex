using UnityEngine;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Show
{
    /// <summary>
    /// Места пешек на поле — для движения и эффектов. Реализует сторона поля и регистрирует себя в
    /// <see cref="BattleShowBus"/>. Ответы о точках — только чтение; пешки нет на этой стороне — <c>null</c>
    /// </summary>
    public interface IPawnPlaces
    {
        /// <summary>
        /// Поставить на поле пешек этой стороны, которых касается показ. Вызывается до начала атаки: атакующий сразу
        /// спросит, куда идти
        /// </summary>
        void BringTargets(AbilityShow show);

        /// <summary>Откуда пешка начинает атаку</summary>
        Transform GetStartPoint(ExamplePawn pawn);

        /// <summary>Куда приходит атакующий, когда пешка — цель</summary>
        Transform GetTargetPoint(ExamplePawn pawn);

        /// <summary>Где пешка стоит — точка пола</summary>
        Transform GetFloorPoint(ExamplePawn pawn);

        /// <summary>Точка эффектов удара по пешке</summary>
        Transform GetHitPoint(ExamplePawn pawn);
    }
}
