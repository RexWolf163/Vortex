using System;
using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Settings
{
    /// <summary>
    /// Рабочая копия уровней фактов и порогов вывода (область отчёта): уровень по виду факта (все виды, кроме доменного
    /// факта), уровни доменных ключей, пороги лога и журнала боя. Неизменяема; строит владелец расчёта один раз.
    /// </summary>
    /// <remarks>
    /// Конструктор проверяет собственные инварианты таблиц (громкий отказ): каждый вид, кроме доменного факта, ровно
    /// один раз; строки доменного факта нет; доменные ключи непусты и уникальны. Предикаты этих правил и известности
    /// уровня — общие для сборки рабочей копии и самопроверки ассета настроек (отклонение О-74); словарь доменных
    /// уровней — только хранение. Решение «собирать ли факт» — правила отчёта, не этот тип.
    /// </remarks>
    public sealed class ReportLevels
    {
        private readonly FactLevel[] _kindLevels;
        private readonly Dictionary<string, FactLevel> _domainLevels;

        /// <summary>
        /// Уровни и пороги
        /// </summary>
        /// <param name="kindLevels">Строки «вид → уровень»</param>
        /// <param name="domainLevels">Строки «доменный ключ → уровень»</param>
        /// <param name="logThreshold">Порог вывода в лог</param>
        /// <param name="journalThreshold">Порог вывода в журнал боя</param>
        /// <exception cref="ArgumentException">Таблица нарушает инварианты</exception>
        internal ReportLevels(IReadOnlyList<FactLevelEntry> kindLevels, IReadOnlyList<DomainLevelEntry> domainLevels,
            FactLevel logThreshold, FactLevel journalThreshold)
        {
            var kinds = Enum.GetValues(typeof(FactKind));
            _kindLevels = new FactLevel[kinds.Length];
            for (var i = 0; i < kindLevels.Count; i++)
            {
                var entry = kindLevels[i];
                if (!IsTableKind(entry.Kind))
                    throw new ArgumentException("Таблица уровней: у доменного факта уровень задаёт таблица доменных ключей.");
                if (!IsKnownKind(entry.Kind) || IndexOfKind(kindLevels, entry.Kind, i) >= 0)
                    throw new ArgumentException($"Таблица уровней: вид факта «{entry.Kind}» повторяется или неизвестен.");
                _kindLevels[(int)entry.Kind] = entry.Level;
            }

            for (var i = 0; i < kinds.Length; i++)
            {
                var kind = (FactKind)kinds.GetValue(i);
                if (IsTableKind(kind) && IndexOfKind(kindLevels, kind, kindLevels.Count) < 0)
                    throw new ArgumentException($"Таблица уровней: нет уровня для вида факта «{kind}».");
            }

            _domainLevels = new Dictionary<string, FactLevel>(domainLevels.Count, StringComparer.Ordinal);
            for (var i = 0; i < domainLevels.Count; i++)
            {
                var entry = domainLevels[i];
                if (!IsValidDomainKey(entry.Key))
                    throw new ArgumentException("Таблица доменных уровней: пустой ключ.");
                if (IndexOfDomainKey(domainLevels, entry.Key, i) >= 0)
                    throw new ArgumentException($"Таблица доменных уровней: ключ «{entry.Key}» повторяется.");
                _domainLevels.Add(entry.Key, entry.Level);
            }

            LogThreshold = logThreshold;
            JournalThreshold = journalThreshold;
        }

        /// <summary>Порог вывода в лог</summary>
        public FactLevel LogThreshold { get; }

        /// <summary>Порог вывода в журнал боя</summary>
        public FactLevel JournalThreshold { get; }

        /// <summary>
        /// Уровень вида факта
        /// </summary>
        /// <exception cref="ArgumentException">Доменный факт — его уровень по ключу</exception>
        public FactLevel LevelOf(FactKind kind) => kind == FactKind.DomainFact
            ? throw new ArgumentException("Уровень доменного факта задаёт таблица доменных ключей.", nameof(kind))
            : _kindLevels[(int)kind];

        /// <summary>
        /// Уровень доменного факта по ключу
        /// </summary>
        /// <exception cref="KeyNotFoundException">Ключа нет в таблице (ТЗ: доменный ключ без уровня — исключение)</exception>
        public FactLevel LevelOfDomain(string key) => _domainLevels.TryGetValue(key, out var level)
            ? level
            : throw new KeyNotFoundException($"Доменный ключ «{key}» без уровня в настройках ядра.");

        /// <summary>Уровень (или порог) — известное значение перечисления</summary>
        /// <param name="level">Уровень</param>
        internal static bool IsKnownLevel(FactLevel level) => Enum.IsDefined(typeof(FactLevel), level);

        /// <summary>Вид факта — известное значение перечисления</summary>
        /// <param name="kind">Вид факта</param>
        internal static bool IsKnownKind(FactKind kind) => Enum.IsDefined(typeof(FactKind), kind);

        /// <summary>Вид допустим в таблице «вид → уровень»: все, кроме доменного факта (его уровень — по ключу)</summary>
        /// <param name="kind">Вид факта</param>
        internal static bool IsTableKind(FactKind kind) => kind != FactKind.DomainFact;

        /// <summary>
        /// Номер первой строки таблицы «вид → уровень» с этим видом среди первых <paramref name="count"/> строк; −1 —
        /// нет. Повтор строки <c>i</c> — <c>IndexOfKind(table, kind, i) ≥ 0</c>; вида нет — <c>IndexOfKind(table, kind,
        /// table.Count) &lt; 0</c>
        /// </summary>
        /// <param name="table">Строки «вид → уровень»</param>
        /// <param name="kind">Вид факта</param>
        /// <param name="count">Сколько первых строк просматривать</param>
        internal static int IndexOfKind(IReadOnlyList<FactLevelEntry> table, FactKind kind, int count)
        {
            for (var i = 0; i < count; i++)
                if (table[i].Kind == kind)
                    return i;
            return -1;
        }

        /// <summary>Доменный ключ годен: непуст</summary>
        /// <param name="key">Доменный ключ</param>
        internal static bool IsValidDomainKey(string key) => !string.IsNullOrEmpty(key);

        /// <summary>
        /// Номер первой строки таблицы доменных уровней с этим ключом (сравнение порядковое) среди первых
        /// <paramref name="count"/> строк; −1 — нет
        /// </summary>
        /// <param name="table">Строки «доменный ключ → уровень»</param>
        /// <param name="key">Доменный ключ</param>
        /// <param name="count">Сколько первых строк просматривать</param>
        internal static int IndexOfDomainKey(IReadOnlyList<DomainLevelEntry> table, string key, int count)
        {
            for (var i = 0; i < count; i++)
                if (string.Equals(table[i].Key, key, StringComparison.Ordinal))
                    return i;
            return -1;
        }
    }
}
