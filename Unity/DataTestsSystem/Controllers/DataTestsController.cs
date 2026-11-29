using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.Unity.DataTestsSystem.Controllers
{
    /// <summary>
    /// Запуск проверок данных, хранение последнего отчёта по каждой и ведение подтверждённых отклонений.
    /// Проверки — все реализации <see cref="IDataCheck"/>, найденные через <see cref="TypeCache"/>.
    /// Отчёты живут в памяти редактора до перезагрузки домена; отклонения — в <see cref="DataTestsSettings"/>
    /// (<c>ProjectSettings</c>).
    /// </summary>
    /// <remarks>
    /// После каждого прогона отклонения этой проверки сверяются с отчётом: не найденное помечается
    /// «устарело», найденное снова — пометка снимается.
    /// </remarks>
    public static class DataTestsController
    {
        private const string LogPrefix = "[DataTests]";

        private static readonly Dictionary<string, CheckReport> Reports = new();
        private static readonly Dictionary<string, CheckStatistics> StatisticsCache = new();
        private static List<IDataCheck> _checks;
        private static HashSet<string> _ignoredIndex;

        /// <summary>Отчёт проверки обновился; аргумент — Id проверки.</summary>
        public static event Action<string> OnReportChanged;

        /// <summary>Изменился список подтверждённых отклонений.</summary>
        public static event Action OnIgnoredChanged;

        #region Checks & runs

        /// <summary>Все проверки проекта, по названию.</summary>
        /// <exception cref="InvalidOperationException">Две проверки объявили один Id.</exception>
        public static IReadOnlyList<IDataCheck> GetChecks() => _checks ??= DiscoverChecks();

        /// <summary>Проверка по Id; null, если такой нет.</summary>
        public static IDataCheck GetCheck(string checkId)
        {
            foreach (var check in GetChecks())
                if (check.Id == checkId)
                    return check;
            return null;
        }

        /// <summary>Последний отчёт проверки; null, если она ещё не запускалась.</summary>
        public static CheckReport GetReport(string checkId) =>
            checkId != null && Reports.TryGetValue(checkId, out var report) ? report : null;

        /// <summary>Запустить проверку типа <typeparamref name="T"/>.</summary>
        public static CheckReport Run<T>() where T : IDataCheck
        {
            foreach (var check in GetChecks())
                if (check is T)
                    return Run(check);
            throw new InvalidOperationException($"{LogPrefix} Проверка {typeof(T).Name} не найдена.");
        }

        /// <summary>
        /// Запустить одну проверку. Возвращает отчёт; null — прогон отменён пользователем.
        /// </summary>
        public static CheckReport Run(IDataCheck check)
        {
            if (check == null)
                throw new ArgumentNullException(nameof(check));

            var progress = new EditorCheckProgress(check.Title);
            try
            {
                return RunAndStore(check, LoadSettings(), progress);
            }
            catch (OperationCanceledException)
            {
                Debug.Log($"{LogPrefix} «{check.Title}»: прогон отменён.");
                return null;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        /// <summary>Запустить все проверки подряд. Отмена прерывает текущую и все оставшиеся.</summary>
        public static void RunAll()
        {
            var settings = LoadSettings();
            var checks = GetChecks();
            try
            {
                for (var i = 0; i < checks.Count; i++)
                {
                    var title = $"{checks[i].Title} ({i + 1}/{checks.Count})";
                    RunAndStore(checks[i], settings, new EditorCheckProgress(title));
                }
            }
            catch (OperationCanceledException)
            {
                Debug.Log($"{LogPrefix} Прогон всех проверок отменён.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static CheckReport RunAndStore(IDataCheck check, DataTestsSettings settings, ICheckProgress progress)
        {
            var report = check.Run(settings, progress);
            if (report == null || report.CheckId != check.Id)
                throw new InvalidOperationException(
                    $"{LogPrefix} «{check.Title}» вернула отчёт не со своим Id ({report?.CheckId ?? "null"}).");

            Reports[check.Id] = report;
            StatisticsCache.Remove(check.Id);
            UpdateStale(settings, report);
            LogSummary(report, GetStatistics(report));
            OnReportChanged?.Invoke(check.Id);
            return report;
        }

        #endregion

        #region Fix

        /// <summary>Находки категории последнего отчёта можно исправить: проверка умеет и есть что исправлять.</summary>
        public static bool CanFix(string checkId, string categoryId) =>
            GetCheck(checkId) is IFixableCheck fixable && fixable.CanFix(categoryId) &&
            CountFixable(checkId, categoryId) > 0;

        /// <summary>Число находок категории последнего отчёта, которые пойдут в исправление (без отклонений).</summary>
        public static int CountFixable(string checkId, string categoryId)
        {
            var report = GetReport(checkId);
            if (report == null)
                return 0;

            var count = 0;
            foreach (var finding in report.Findings)
                if (finding.CategoryId == categoryId && !IsIgnored(checkId, finding))
                    count++;
            return count;
        }

        /// <summary>
        /// Исправить находки категории последнего отчёта (подтверждённые отклонения не трогаются) и перезапустить
        /// проверку. Отмена прерывает исправление; уже исправленное остаётся, проверка всё равно перезапускается.
        /// </summary>
        /// <exception cref="InvalidOperationException">Проверка не умеет исправлять эту категорию или не запускалась.</exception>
        public static void Fix(string checkId, string categoryId)
        {
            if (GetCheck(checkId) is not IFixableCheck check || !check.CanFix(categoryId))
                throw new InvalidOperationException(
                    $"{LogPrefix} Проверка «{checkId}» не исправляет категорию «{categoryId}».");

            var report = GetReport(checkId) ?? throw new InvalidOperationException(
                $"{LogPrefix} Проверка «{checkId}» ещё не запускалась — исправлять нечего.");

            var findings = new List<CheckFinding>();
            var ignored = new List<CheckFinding>();
            foreach (var finding in report.Findings)
            {
                if (finding.CategoryId != categoryId)
                    continue;
                (IsIgnored(checkId, finding) ? ignored : findings).Add(finding);
            }

            var title = report.GetCategory(categoryId).Title;
            try
            {
                var summary = check.Fix(categoryId, findings, ignored,
                    new EditorCheckProgress($"{check.Title}: исправление «{title}»"));
                Debug.Log($"{LogPrefix} «{check.Title}», исправление «{title}»: {summary}");
            }
            catch (OperationCanceledException)
            {
                Debug.Log($"{LogPrefix} «{check.Title}»: исправление «{title}» отменено.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            Run(check);
        }

        #endregion

        #region Ignored (подтверждённые отклонения)

        /// <summary>Сводка отчёта с учётом подтверждённых отклонений (кэшируется до их изменения).</summary>
        public static CheckStatistics GetStatistics(CheckReport report)
        {
            if (StatisticsCache.TryGetValue(report.CheckId, out var cached) &&
                Reports.TryGetValue(report.CheckId, out var stored) && ReferenceEquals(stored, report))
                return cached;

            var statistics = report.ComputeStatistics(f => IsIgnored(report.CheckId, f));
            if (Reports.TryGetValue(report.CheckId, out stored) && ReferenceEquals(stored, report))
                StatisticsCache[report.CheckId] = statistics;
            return statistics;
        }

        /// <summary>Находка — подтверждённое отклонение.</summary>
        public static bool IsIgnored(string checkId, CheckFinding finding)
        {
            var index = GetIgnoredIndex();
            return index.Count > 0 && index.Contains(IndexKey(checkId, finding.Key));
        }

        /// <summary>Подтверждённые отклонения всех проверок.</summary>
        public static IReadOnlyList<IgnoredFinding> GetIgnored() => LoadSettings().Ignored;

        /// <summary>Подтвердить отклонение.</summary>
        public static void Ignore(string checkId, CheckFinding finding)
        {
            var settings = LoadSettings();
            var category = GetReport(checkId)?.GetCategory(finding.CategoryId);
            settings.AddIgnored(new IgnoredFinding(checkId, finding, category?.Title, DateTime.Now));
            SaveIgnored(settings);
        }

        /// <summary>Снова проверять: убрать отклонение из списка.</summary>
        public static void Unignore(string checkId, string key)
        {
            var settings = LoadSettings();
            if (settings.RemoveIgnored(checkId, key))
                SaveIgnored(settings);
        }

        private static void UpdateStale(DataTestsSettings settings, CheckReport report)
        {
            var hasEntries = false;
            foreach (var entry in settings.Ignored)
                hasEntries |= entry.CheckId == report.CheckId;
            if (!hasEntries)
                return;

            var keys = new HashSet<string>();
            foreach (var finding in report.Findings)
                keys.Add(finding.Key);

            var changed = false;
            for (var i = 0; i < settings.Ignored.Count; i++)
            {
                var entry = settings.Ignored[i];
                if (entry.CheckId != report.CheckId)
                    continue;

                var stale = !keys.Contains(entry.Key);
                if (stale == entry.Stale)
                    continue;

                settings.ReplaceIgnored(i, entry.WithStale(stale, report.RunAt));
                changed = true;
            }

            if (changed)
                SaveIgnored(settings);
        }

        private static void SaveIgnored(DataTestsSettings settings)
        {
            settings.SaveToDisk();
            _ignoredIndex = null;
            StatisticsCache.Clear();
            OnIgnoredChanged?.Invoke();
        }

        private static HashSet<string> GetIgnoredIndex()
        {
            if (_ignoredIndex != null)
                return _ignoredIndex;

            _ignoredIndex = new HashSet<string>();
            foreach (var entry in GetIgnored())
                _ignoredIndex.Add(IndexKey(entry.CheckId, entry.Key));
            return _ignoredIndex;
        }

        private static string IndexKey(string checkId, string key) => $"{checkId}\n{key}";

        #endregion

        #region Settings

        /// <summary>Настройки проекта (<c>ProjectSettings/DataTestsSettings.asset</c>); создаются при первом обращении.</summary>
        public static DataTestsSettings LoadSettings() => DataTestsSettings.instance;

        #endregion

        private static void LogSummary(CheckReport report, CheckStatistics s)
        {
            var ignored = s.Ignored > 0 ? $", подтверждённых отклонений {s.Ignored}" : string.Empty;
            var message = $"{LogPrefix} «{report.Title}»: найдено {s.Total}, норма {s.Ok}, " +
                          $"предупреждений {s.Warnings}, ошибок {s.Errors}{ignored} " +
                          $"(файлов {report.ScannedFiles}, пропущено {report.SkippedFiles}).";
            if (s.Errors > 0)
                Debug.LogError(message);
            else if (s.Warnings > 0)
                Debug.LogWarning(message);
            else
                Debug.Log(message);
        }

        private static List<IDataCheck> DiscoverChecks()
        {
            var result = new List<IDataCheck>();
            var ids = new Dictionary<string, Type>();
            foreach (var type in TypeCache.GetTypesDerivedFrom<IDataCheck>())
            {
                if (type.IsAbstract || type.IsInterface || type.ContainsGenericParameters)
                    continue;

                var check = (IDataCheck)Activator.CreateInstance(type);
                if (string.IsNullOrEmpty(check.Id))
                    throw new InvalidOperationException($"{LogPrefix} {type.FullName}: пустой Id проверки.");
                if (!ids.TryAdd(check.Id, type))
                    throw new InvalidOperationException(
                        $"{LogPrefix} Id «{check.Id}» объявлен дважды: {ids[check.Id].FullName} и {type.FullName}.");
                result.Add(check);
            }

            result.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.CurrentCulture));
            return result;
        }

        /// <summary>
        /// Прогресс через отменяемый прогресс-бар редактора. Перерисовка не чаще раза в 100 мс,
        /// иначе на тысячах файлов бар тормозит прогон.
        /// </summary>
        private sealed class EditorCheckProgress : ICheckProgress
        {
            private const double RedrawIntervalSeconds = 0.1;

            private readonly string _title;
            private double _nextRedraw;
            private bool _cancelled;

            public EditorCheckProgress(string title) => _title = title;

            public bool Report(string info, float progress)
            {
                var now = EditorApplication.timeSinceStartup;
                if (now < _nextRedraw)
                    return _cancelled;

                _nextRedraw = now + RedrawIntervalSeconds;
                _cancelled = EditorUtility.DisplayCancelableProgressBar(_title, info, progress);
                return _cancelled;
            }
        }
    }
}
