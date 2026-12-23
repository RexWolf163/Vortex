namespace Vortex.BattleSystem.Examples.Vocabulary
{
    /// <summary>
    /// Виды обращения механики образца — открытые ключи, дополняющие резерв основы. Каждый ключ должен стоять строкой в
    /// каталоге видов настроек основы (BattleSystemImpactRulesSettings): оттуда их выбирают пресеты логик. Сравнение —
    /// порядковое (Ordinal). Значения сохраняются в пресетах — не менять; новые виды дописывают пакеты образца по мере
    /// появления.
    /// </summary>
    public static class ExampleCallKinds
    {
        /// <summary>
        /// Удар: урон по цели, в том числе от срабатывания черты (яд). Реакции меняют урон с приоритетом строго выше 200:
        /// на 200 удар способности подводит итог
        /// </summary>
        public const string Hit = "example.hit";

        /// <summary>
        /// Сдвиг времени: отсчёт хода всех пешек уменьшается на минимальный остаток — равносильно тикам по 1 до первого
        /// нуля
        /// </summary>
        public const string TimeAdvance = "example.time.advance";

        /// <summary>Начало хода пешки: новое значение отсчёта, эффекты «в начале хода», восстановление зарядов</summary>
        public const string TurnStart = "example.turn.start";

        /// <summary>Конец хода пешки: уменьшение длительности черт носителя</summary>
        public const string TurnEnd = "example.turn.end";

        /// <summary>
        /// Расстановка отсчёта: отсчёт хода по формуле без начала хода — первая расстановка на входе боя в «бой» и
        /// оживление пешки. При загрузке боя не идёт: отсчёты восстанавливаются из сохранения
        /// </summary>
        public const string CountdownSet = "example.countdown.set";

        /// <summary>
        /// Предрасчёт способности: логики называют цену, черты всех пешек её меняют или запрещают применение, выносится
        /// ответ «можно» или «нельзя». Один вид и для запроса без применения, и для первого шага применения
        /// </summary>
        public const string AbilityForecast = "example.ability.forecast";

        /// <summary>Оплата способности: списание цены, дочерний кадр предрасчёта после ответа «можно»</summary>
        public const string AbilityPayment = "example.ability.payment";

        /// <summary>После удара: дочерний кадр удара по целям, в которые он попал</summary>
        public const string AfterHit = "example.hit.after";

        /// <summary>
        /// Поддержка: шаг применения после ударов — лечение, восстановление маны, воскрешение, снятие дебаффов
        /// </summary>
        public const string AbilitySupport = "example.ability.support";

        /// <summary>Завершение: последний шаг применения способности — баффы и скидка на следующее применение</summary>
        public const string AbilityFinish = "example.ability.finish";

        /// <summary>Перезарядка: восстановление зарядов способности, дочерний кадр начала хода</summary>
        public const string AbilityRecharge = "example.ability.recharge";
    }
}
