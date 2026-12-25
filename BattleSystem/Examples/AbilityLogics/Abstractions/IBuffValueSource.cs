using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Логика баффа, которую видно в способности: что бафф меняет, насколько или как долго. Спрашивает
    /// <see cref="Logics.ApplyBuff"/> по пресету — баффа ещё ни на ком нет.
    /// </summary>
    /// <remarks>Только чтение — без броска и записи.</remarks>
    public interface IBuffValueSource
    {
        /// <summary>Что меняет эта логика; ничего из перечня — <see cref="BuffEffect.None"/></summary>
        BuffEffect Effect { get; }

        /// <summary>У логики есть число; нет — она только называет эффект баффа</summary>
        bool HasValue { get; }

        /// <summary>Число логики ×100; спрашивают, только если оно есть</summary>
        /// <param name="source">Пешка, которая накладывает бафф</param>
        /// <param name="strength">Сила баффа из способности, целые проценты или единицы</param>
        long GetValue(ExamplePawn source, int strength);
    }
}
