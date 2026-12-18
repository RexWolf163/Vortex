namespace Vortex.BattleSystem.BuffSystemV2.Model.Enums
{
    /// <summary>
    /// Вид значения, записанного логикой в метаданные экземпляра. В сохранении вид передаётся буквой-префиксом строки,
    /// не именем перечисления. Значения явные, новые — только в конец.
    /// </summary>
    public enum MetaValueKind
    {
        /// <summary>Не задано</summary>
        None = 0,

        /// <summary>Целое (дробные — ×100 по выбору логики)</summary>
        Int = 1,

        /// <summary>Признак</summary>
        Bool = 2,

        /// <summary>Строка</summary>
        String = 3
    }
}
