using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Факт отчёта — событие действия, не число (числа живут в кадрах): номер, кадр, вид, уровень, автор, ключ логики,
    /// источник, цель, носитель логики, пресет, бросок, доменный ключ. Неприменимые поля — null или <c>default</c>.
    /// Не сохраняется.
    /// </summary>
    public readonly struct Fact
    {
        /// <summary>
        /// Факт
        /// </summary>
        /// <param name="number">Номер факта в отчёте</param>
        /// <param name="frame">Кадр, в котором случилось событие; null — факт вне кадра</param>
        /// <param name="kind">Вид факта</param>
        /// <param name="level">Уровень подробности</param>
        /// <param name="author">Автор события; <see cref="LogicAuthor.None"/> — владелец или правила</param>
        /// <param name="logicKey">Ключ импорта логики</param>
        /// <param name="source">Источник</param>
        /// <param name="target">Цель</param>
        /// <param name="carrierId">Id носителя логики</param>
        /// <param name="presetId">Id пресета</param>
        /// <param name="roll">Бросок шанса</param>
        /// <param name="domainKey">Доменный ключ субпакета (для <see cref="FactKind.DomainFact"/>)</param>
        internal Fact(int number, ReactionFrame frame, FactKind kind, FactLevel level, LogicAuthor author,
            string logicKey, object source, object target, string carrierId, string presetId, RollResult roll,
            string domainKey)
        {
            Number = number;
            Frame = frame;
            Kind = kind;
            Level = level;
            Author = author;
            LogicKey = logicKey;
            Source = source;
            Target = target;
            CarrierId = carrierId;
            PresetId = presetId;
            Roll = roll;
            DomainKey = domainKey;
        }

        /// <summary>Номер факта в отчёте</summary>
        public int Number { get; }

        /// <summary>Кадр, в котором случилось событие; null — факт вне кадра</summary>
        public ReactionFrame Frame { get; }

        /// <summary>Вид факта</summary>
        public FactKind Kind { get; }

        /// <summary>Уровень подробности</summary>
        public FactLevel Level { get; }

        /// <summary>Автор события; <see cref="LogicAuthor.None"/> — владелец или правила</summary>
        public LogicAuthor Author { get; }

        /// <summary>Ключ импорта логики</summary>
        public string LogicKey { get; }

        /// <summary>Источник</summary>
        public object Source { get; }

        /// <summary>Цель</summary>
        public object Target { get; }

        /// <summary>Id носителя логики</summary>
        public string CarrierId { get; }

        /// <summary>Id пресета</summary>
        public string PresetId { get; }

        /// <summary>Бросок шанса (для <see cref="FactKind.ChanceRoll"/>)</summary>
        public RollResult Roll { get; }

        /// <summary>Доменный ключ субпакета (для <see cref="FactKind.DomainFact"/>)</summary>
        public string DomainKey { get; }
    }
}
