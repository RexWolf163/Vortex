namespace Vortex.BattleSystem.Examples.Vocabulary
{
    /// <summary>
    /// Фазы списка доступных пешек образца — значения, которые бой отдаёт основе как фазу ростера, а логики читают,
    /// чтобы решить, реагировать ли. Фаза для основы непрозрачна и имеет тип <c>object</c>: сравнивать через
    /// <c>Equals</c> (порядковое сравнение строк), не через <c>==</c>. Значения — не менять.
    /// </summary>
    public static class ExampleRosterPhases
    {
        /// <summary>Рождение: бой загружает пешки — игровые реакции на наложение черт молчат</summary>
        public const string Birth = "example.phase.birth";

        /// <summary>Бой: пешки загружены, расчёт идёт по правилам боя</summary>
        public const string Battle = "example.phase.battle";
    }
}
