using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.CoreV2.Model.Enums;
using Vortex.Unity.CoreAssetsSystem;

namespace Vortex.BattleSystem.CoreV2.Settings
{
    /// <summary>
    /// Ассет настроек ядра расчёта (роль: порядок модификаторов — область параметров; предел глубины вызовов — область
    /// расчёта действия; уровни и пороги — область отчёта): порядок двух проходов модификаторов, предел глубины
    /// вызовов, таблица «вид факта → уровень», таблица «доменный ключ → уровень», пороги вывода в лог и в журнал боя.
    /// Правит разработчик.
    /// </summary>
    /// <remarks>
    /// Загружает владелец расчёта по <see cref="ResourcePath"/>; ассета нет — исключение. Рабочие копии
    /// (<see cref="ModifierOrder"/>, <see cref="ReportLevels"/>) строит владелец один раз; предел глубины передаёт в
    /// фабрику контекста числом. Имя типа заморожено: по нему
    /// создаётся и ищется ассет. Таблица уровней по умолчанию пуста — её заполняет разработчик (стартовых уровней ТЗ не
    /// задаёт). Самопроверка — в редакторной части.
    /// </remarks>
    [CreateAssetMenu(fileName = nameof(BattleCoreSettings), menuName = "Vortex/Settings/Battle Core")]
    public sealed partial class BattleCoreSettings : ScriptableObject, ICoreAsset
    {
        /// <summary>Путь ассета в Resources</summary>
        public const string ResourcePath = "Settings/" + nameof(BattleCoreSettings);

        [SerializeField]
        private ModifierPass[] modifierOrder = { ModifierPass.Additive, ModifierPass.Multiplicative };

        [SerializeField]
        private int maxCallDepth = 64;

        [SerializeField]
        private FactLevelEntry[] factLevels = new FactLevelEntry[0];

        [SerializeField]
        private DomainLevelEntry[] domainLevels = new DomainLevelEntry[0];

        [SerializeField]
        private FactLevel logThreshold = FactLevel.Main;

        [SerializeField]
        private FactLevel journalThreshold = FactLevel.Main;

        /// <summary>Порядок проходов модификаторов (каждый проход ровно один раз)</summary>
        public IReadOnlyList<ModifierPass> ModifierPassOrder => modifierOrder;

        /// <summary>
        /// Предел глубины стека вызовов расчёта (вложенные вызовы и кадры) — предохранитель от непредусмотренного
        /// цикла: превышение — исключение (О-61). От 1 до <see cref="MaxCallDepthLimit"/>
        /// </summary>
        public int MaxCallDepth => maxCallDepth;

        /// <summary>Таблица «вид факта → уровень» (без доменного факта)</summary>
        public IReadOnlyList<FactLevelEntry> FactLevels => factLevels;

        /// <summary>Таблица «доменный ключ → уровень»</summary>
        public IReadOnlyList<DomainLevelEntry> DomainLevels => domainLevels;

        /// <summary>Порог вывода в лог: выводятся уровни не подробнее порога</summary>
        public FactLevel LogThreshold => logThreshold;

        /// <summary>Порог вывода в журнал боя: выводятся уровни не подробнее порога</summary>
        public FactLevel JournalThreshold => journalThreshold;

        /// <summary>Наибольший допустимый предел глубины вызовов: выше — предохранитель уже не защищает от падения</summary>
        public const int MaxCallDepthLimit = 1024;

        /// <summary>
        /// Предел глубины стека вызовов годен: от 1 до <see cref="MaxCallDepthLimit"/>. Правило области расчёта действия
        /// (О2; роль ассета — О-67), общее для фабрики контекста и самопроверки ассета (отклонение О-74)
        /// </summary>
        /// <param name="depth">Предел глубины вызовов</param>
        internal static bool IsValidMaxCallDepth(int depth) => depth >= 1 && depth <= MaxCallDepthLimit;
    }
}
