#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEditor;
using Vortex.BattleSystem.CoreV2.Model.Enums;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.CoreV2.Settings
{
    /// <summary>
    /// Редакторная часть ассета настроек ядра: самопроверка для тестов данных и её показ в инспекторе (из одного
    /// источника) — порядок проходов, таблица уровней видов фактов, таблица доменных уровней, пороги вывода, предел
    /// глубины вызовов.
    /// </summary>
    /// <remarks>
    /// Каждое правило — общий предикат своей области, тот же, что у сборки рабочих копий и фабрики контекста
    /// (<see cref="ModifierOrder"/>, <see cref="ReportLevels"/>, <see cref="IsValidMaxCallDepth"/>; отклонение О-74);
    /// замечание — на строку, с путём поля. Неизвестный вид и строка доменного факта в проверку повтора не идут (без
    /// каскада). Пустая таблица уровней нового ассета — замечание на каждый вид (отклонение О-78).
    /// Самопроверка только читает; показ в инспекторе держит кэш замечаний до изменения данных (<c>OnValidate</c>);
    /// публичных свойств в этой части нет.
    /// </remarks>
    public sealed partial class BattleCoreSettings : ISelfCheck
    {
        /// <summary>
        /// Самопроверка настроек ядра: каждое нарушение правил рабочих копий и фабрики контекста — ошибка с путём поля
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            CheckModifierOrder(issues);
            CheckFactLevels(issues);
            CheckDomainLevels(issues);
            if (!ReportLevels.IsKnownLevel(logThreshold))
                issues.Add(Error(nameof(logThreshold), $"Неизвестный порог «{logThreshold}»."));
            if (!ReportLevels.IsKnownLevel(journalThreshold))
                issues.Add(Error(nameof(journalThreshold), $"Неизвестный порог «{journalThreshold}»."));
            if (!IsValidMaxCallDepth(maxCallDepth))
                issues.Add(Error(nameof(maxCallDepth),
                    $"Предел глубины вызовов {maxCallDepth} вне диапазона 1…{MaxCallDepthLimit} — фабрика контекста " +
                    "откажет."));
            return issues;
        }

        /// <summary>Замечания для показа в инспекторе — кэш самопроверки; null — пересобрать на ближайшей перерисовке</summary>
        private IReadOnlyList<SelfCheckIssue> _shownIssues;

        /// <summary>
        /// Замечания самопроверки под полями ассета: самопроверка — один раз до изменения данных (кэш сбрасывает
        /// <see cref="OnValidate"/>), на перерисовке — только показ
        /// </summary>
        [OnInspectorGUI, PropertyOrder(1)]
        private void DrawSelfCheck()
        {
            _shownIssues ??= SelfCheck();
            for (var i = 0; i < _shownIssues.Count; i++)
                EditorGUILayout.HelpBox($"{_shownIssues[i].Field}: {_shownIssues[i].Message}", MessageType.Error);
        }

        /// <summary>Данные ассета изменены (инспектор, отмена, загрузка) — сбросить кэш показа самопроверки</summary>
        private void OnValidate() => _shownIssues = null;

        /// <summary>Порядок проходов: длина 2, каждый проход известен, проходы различны</summary>
        private void CheckModifierOrder(List<SelfCheckIssue> issues)
        {
            var validLength = ModifierOrder.IsValidLength(modifierOrder.Length);
            if (!validLength)
                issues.Add(Error(nameof(modifierOrder),
                    "Порядок проходов: должно быть ровно два прохода — каждый тип модификатора ровно один раз."));

            var known = true;
            for (var i = 0; i < modifierOrder.Length; i++)
            {
                if (ModifierOrder.IsKnownPass(modifierOrder[i]))
                    continue;
                known = false;
                issues.Add(Error($"{nameof(modifierOrder)}[{i}]", $"Неизвестный проход «{modifierOrder[i]}»."));
            }

            if (validLength && known && !ModifierOrder.AreDistinct(modifierOrder[0], modifierOrder[1]))
                issues.Add(Error(nameof(modifierOrder),
                    "Проходы совпадают — каждый тип модификатора ровно один раз."));
        }

        /// <summary>Таблица уровней видов: вид известен, не доменный факт, без повторов; уровень известен; полнота</summary>
        private void CheckFactLevels(List<SelfCheckIssue> issues)
        {
            for (var i = 0; i < factLevels.Length; i++)
            {
                var entry = factLevels[i];
                var path = $"{nameof(factLevels)}[{i}]";
                if (!ReportLevels.IsKnownKind(entry.Kind))
                    issues.Add(Error(path, $"Неизвестный вид факта «{entry.Kind}»."));
                else if (!ReportLevels.IsTableKind(entry.Kind))
                    issues.Add(Error(path, "Строка доменного факта: его уровень задаёт таблица доменных ключей."));
                else
                {
                    var first = ReportLevels.IndexOfKind(factLevels, entry.Kind, i);
                    if (first >= 0)
                        issues.Add(Error(path, $"Вид факта «{entry.Kind}» повторяет строку {first}."));
                }

                if (!ReportLevels.IsKnownLevel(entry.Level))
                    issues.Add(Error(path, $"Неизвестный уровень «{entry.Level}»."));
            }

            var kinds = Enum.GetValues(typeof(FactKind));
            for (var i = 0; i < kinds.Length; i++)
            {
                var kind = (FactKind)kinds.GetValue(i);
                if (ReportLevels.IsTableKind(kind) && ReportLevels.IndexOfKind(factLevels, kind, factLevels.Length) < 0)
                    issues.Add(Error($"{nameof(factLevels)}[{kind}]",
                        $"Нет уровня для вида факта «{kind}» — у каждого вида факта есть уровень."));
            }
        }

        /// <summary>Таблица доменных уровней: ключ непуст и не повторяется (порядково); уровень известен</summary>
        private void CheckDomainLevels(List<SelfCheckIssue> issues)
        {
            for (var i = 0; i < domainLevels.Length; i++)
            {
                var entry = domainLevels[i];
                var path = $"{nameof(domainLevels)}[{i}]";
                if (!ReportLevels.IsValidDomainKey(entry.Key))
                    issues.Add(Error(path, "Пустой доменный ключ."));
                else
                {
                    var first = ReportLevels.IndexOfDomainKey(domainLevels, entry.Key, i);
                    if (first >= 0)
                        issues.Add(Error(path, $"Доменный ключ «{entry.Key}» повторяет строку {first}."));
                }

                if (!ReportLevels.IsKnownLevel(entry.Level))
                    issues.Add(Error(path, $"Неизвестный уровень «{entry.Level}»."));
            }
        }

        private static SelfCheckIssue Error(string field, string message) =>
            new(field, SelfCheckIssueKind.Error, message);
    }
}
#endif
