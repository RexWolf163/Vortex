namespace Vortex.BattleSystem.ImpactRules.Settings
{
    /// <summary>
    /// Неизменяемые ряды шкалы приоритетов, на которых держатся реакции основы. Ассет настроек обязан содержать эти ряды
    /// с этими значениями.
    /// </summary>
    public static class ReservedPriority
    {
        /// <summary>Валидатор — последняя реакция кадра</summary>
        public const int Validator = 0;

        /// <summary>Эффекты наложения и снятия</summary>
        public const int BaseEffects = 100;
    }
}
