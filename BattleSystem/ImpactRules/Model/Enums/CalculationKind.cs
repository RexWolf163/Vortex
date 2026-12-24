namespace Vortex.BattleSystem.ImpactRules.Model.Enums
{
    /// <summary>
    /// Вид расчёта действия: каким был признак превью системы, когда действие создали. Он же — содержимое первой записи
    /// журнала каждого кадра (<see cref="JournalTags.CalculationKind"/>).
    /// </summary>
    public enum CalculationKind
    {
        /// <summary>Бой: расчёт меняет настоящие значения, факты уходят наружу.</summary>
        Live = 0,

        /// <summary>
        /// Превью: расчёт идёт в слоты превью, настоящие значения и набор носителей не меняются, факты наружу не уходят.
        /// </summary>
        Preview = 1
    }
}
