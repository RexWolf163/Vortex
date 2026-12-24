#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.ImpactRules.Settings
{
    /// <summary>
    /// Редакторная часть ассета настроек основы: самопроверка для тестов данных. Только читает; данные не чинит.
    /// </summary>
    public sealed partial class BattleSystemImpactRulesSettings : ISelfCheck
    {
        /// <summary>
        /// Самопроверка: ряды эффектов (100) и валидатора (0) — по ключу, ровно по одному и со своим значением; ключи рядов
        /// непусты и не повторяются; каталог видов — ключи непусты и не повторяются, каждый вид резерва
        /// основы есть (неизменяемость выводится из ключа); словарь тегов — так же, каждый системный тег основы есть;
        /// предел цепочки допустим; у логики валидатора приоритет 0.
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            issues.AddResourcesDuplicates(this);
            CheckPriorityScale(issues);
            CheckCallKinds(issues);
            CheckJournalTags(issues);
            if (!IsValidMaxChainLength(maxChainLength))
                issues.Add(Error(nameof(maxChainLength),
                    $"Предел длины цепочки {maxChainLength} меньше 1 — контроллер основы откажет."));
            if (validator != null)
            {
                if (validator.Priority != ReservedPriority.Validator)
                    issues.Add(Error(nameof(validator),
                        $"Приоритет логики валидатора {validator.Priority}, ожидается {ReservedPriority.Validator}."));
                issues.AddNested(nameof(validator), validator);
            }

            return issues;
        }

        private void CheckPriorityScale(List<SelfCheckIssue> issues)
        {
            if (priorityScale == null)
            {
                issues.Add(Error(nameof(priorityScale), "Шкала приоритетов не задана."));
                return;
            }

            var keys = new HashSet<string>(StringComparer.Ordinal);
            var effectsRows = 0;
            var validatorRows = 0;
            for (var i = 0; i < priorityScale.Length; i++)
            {
                var path = $"{nameof(priorityScale)}[{i}]";
                var band = priorityScale[i];
                if (band == null)
                {
                    issues.Add(Error(path, "Пустой ряд шкалы."));
                    continue;
                }

                if (string.IsNullOrEmpty(band.Key))
                    issues.Add(Error(path, "Ключ ряда не задан."));
                else if (!keys.Add(band.Key))
                    issues.Add(Error(path, $"Ключ ряда «{band.Key}» повторяется."));

                if (string.Equals(band.Key, PriorityBandKeys.Effects, StringComparison.Ordinal))
                {
                    effectsRows++;
                    CheckReservedValue(issues, path, band, ReservedPriority.BaseEffects);
                }
                else if (string.Equals(band.Key, PriorityBandKeys.Validator, StringComparison.Ordinal))
                {
                    validatorRows++;
                    CheckReservedValue(issues, path, band, ReservedPriority.Validator);
                }
            }

            if (effectsRows != 1)
                issues.Add(Error(nameof(priorityScale),
                    $"Ряд эффектов «{PriorityBandKeys.Effects}» должен быть ровно один, найдено {effectsRows}."));
            if (validatorRows != 1)
                issues.Add(Error(nameof(priorityScale),
                    $"Ряд валидатора «{PriorityBandKeys.Validator}» должен быть ровно один, найдено {validatorRows}."));
        }

        private static void CheckReservedValue(List<SelfCheckIssue> issues, string path, PriorityBand band, int expected)
        {
            if (band.Value != expected)
                issues.Add(Error(path,
                    $"Неизменяемый ряд «{band.Key}» со значением {band.Value}, ожидается {expected}."));
        }

        private void CheckCallKinds(List<SelfCheckIssue> issues)
        {
            if (callKinds == null)
            {
                issues.Add(Error(nameof(callKinds), "Каталог видов обращения не задан."));
                return;
            }

            var keys = new HashSet<string>(StringComparer.Ordinal);
            var reservedFound = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < callKinds.Length; i++)
            {
                var path = $"{nameof(callKinds)}[{i}]";
                var entry = callKinds[i];
                if (entry == null)
                {
                    issues.Add(Error(path, "Пустая запись каталога видов."));
                    continue;
                }

                if (string.IsNullOrEmpty(entry.Key))
                {
                    issues.Add(Error(path, "Ключ вида не задан."));
                    continue;
                }

                if (!keys.Add(entry.Key))
                    issues.Add(Error(path, $"Ключ вида «{entry.Key}» повторяется."));

                if (CallKinds.IsReserved(entry.Key))
                    reservedFound.Add(entry.Key);
            }

            foreach (var reserved in CallKinds.Reserved)
                if (!reservedFound.Contains(reserved))
                    issues.Add(Error(nameof(callKinds), $"В каталоге нет вида резерва основы «{reserved}»."));
        }

        private void CheckJournalTags(List<SelfCheckIssue> issues)
        {
            if (journalTags == null)
            {
                issues.Add(Error(nameof(journalTags), "Словарь тегов журнала кадра не задан."));
                return;
            }

            var keys = new HashSet<string>(StringComparer.Ordinal);
            var systemFound = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < journalTags.Length; i++)
            {
                var path = $"{nameof(journalTags)}[{i}]";
                var entry = journalTags[i];
                if (entry == null)
                {
                    issues.Add(Error(path, "Пустая запись словаря тегов."));
                    continue;
                }

                if (string.IsNullOrEmpty(entry.Key))
                {
                    issues.Add(Error(path, "Ключ тега не задан."));
                    continue;
                }

                if (!keys.Add(entry.Key))
                    issues.Add(Error(path, $"Ключ тега «{entry.Key}» повторяется."));

                if (JournalTags.IsSystem(entry.Key))
                    systemFound.Add(entry.Key);
            }

            foreach (var system in JournalTags.SystemTags)
                if (!systemFound.Contains(system))
                    issues.Add(Error(nameof(journalTags), $"В словаре нет системного тега основы «{system}»."));
        }

        private static SelfCheckIssue Error(string field, string message) =>
            new(field, SelfCheckIssueKind.Error, message);
    }
}
#endif
