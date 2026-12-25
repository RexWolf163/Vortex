using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AI.Logics
{
    /// <summary>Кого и насколько вылечит способность — строка разбора пробы.</summary>
    internal readonly struct HealedPawn
    {
        /// <summary>Строка разбора</summary>
        /// <param name="pawn">Пешка</param>
        /// <param name="restored">Сколько восстановлено, ×100</param>
        /// <param name="isBelowMax">После лечения здоровье меньше максимума</param>
        internal HealedPawn(ExamplePawn pawn, long restored, bool isBelowMax)
        {
            Pawn = pawn;
            Restored = restored;
            IsBelowMax = isBelowMax;
        }

        /// <summary>Пешка</summary>
        internal ExamplePawn Pawn { get; }

        /// <summary>Сколько здоровья восстановлено, ×100; у воскрешения с шансом — с учётом шанса</summary>
        internal long Restored { get; }

        /// <summary>После лечения здоровье меньше максимума: лечение ушло в дело целиком</summary>
        internal bool IsBelowMax { get; }
    }
}
