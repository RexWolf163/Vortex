using System;
using Vortex.BattleSystem.CoreV2.Model.Enums;
using Vortex.BattleSystem.CoreV2.Settings;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Сборка неизменяемых рабочих копий из ассета настроек ядра (роль настроек; отклонения О-41, О-47): порядок
    /// проходов модификаторов (длина 2, каждый проход определён и встречается ровно раз) и уровни фактов с порогами
    /// (каждое значение уровня определено). Строит владелец расчёта один раз; копии общие для контекстов.
    /// </summary>
    /// <remarks>
    /// Загрузки ассета (владелец) и хранения копий здесь нет. Правила корректности — общие предикаты рабочих копий
    /// (<see cref="ModifierOrder"/>, <see cref="ReportLevels"/>), их же зовёт самопроверка ассета в его редакторной
    /// части (отклонение О-74); инварианты таблиц уровней проверяет конструктор <see cref="ReportLevels"/>. Предел
    /// глубины вызовов рабочей копии не имеет — владелец передаёт <see cref="BattleCoreSettings.MaxCallDepth"/> в
    /// фабрику контекста числом. Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    public static class BattleCoreSettingsController
    {
        /// <summary>
        /// Построить рабочую копию порядка проходов модификаторов
        /// </summary>
        /// <param name="settings">Ассет настроек ядра</param>
        /// <exception cref="ArgumentNullException">Ассет — null</exception>
        /// <exception cref="ArgumentException">Длина порядка не 2, проход не определён или проходы совпадают</exception>
        public static ModifierOrder BuildModifierOrder(this BattleCoreSettings settings)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));
            var order = settings.ModifierPassOrder;
            if (!ModifierOrder.IsValidLength(order.Count))
                throw new ArgumentException(
                    "Порядок проходов модификаторов: должно быть ровно два прохода — каждый тип ровно один раз.");
            for (var i = 0; i < order.Count; i++)
                if (!ModifierOrder.IsKnownPass(order[i]))
                    throw new ArgumentException($"Порядок проходов модификаторов: неизвестный проход «{order[i]}».");
            return new ModifierOrder(order[0], order[1]);
        }

        /// <summary>
        /// Построить рабочую копию уровней фактов и порогов вывода
        /// </summary>
        /// <param name="settings">Ассет настроек ядра</param>
        /// <exception cref="ArgumentNullException">Ассет — null</exception>
        /// <exception cref="ArgumentException">Уровень или порог не определён; таблица нарушает инварианты</exception>
        public static ReportLevels BuildReportLevels(this BattleCoreSettings settings)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));
            var kindLevels = settings.FactLevels;
            var domainLevels = settings.DomainLevels;
            for (var i = 0; i < kindLevels.Count; i++)
                if (!ReportLevels.IsKnownLevel(kindLevels[i].Level))
                    throw UnknownLevel(kindLevels[i].Level, $"вид факта «{kindLevels[i].Kind}»");
            for (var i = 0; i < domainLevels.Count; i++)
                if (!ReportLevels.IsKnownLevel(domainLevels[i].Level))
                    throw UnknownLevel(domainLevels[i].Level, $"доменный ключ «{domainLevels[i].Key}»");
            if (!ReportLevels.IsKnownLevel(settings.LogThreshold))
                throw UnknownLevel(settings.LogThreshold, "порог лога");
            if (!ReportLevels.IsKnownLevel(settings.JournalThreshold))
                throw UnknownLevel(settings.JournalThreshold, "порог журнала боя");
            return new ReportLevels(kindLevels, domainLevels, settings.LogThreshold, settings.JournalThreshold);
        }

        private static ArgumentException UnknownLevel(FactLevel level, string place) =>
            new($"Настройки ядра: неизвестный уровень «{level}» — {place}.");
    }
}
