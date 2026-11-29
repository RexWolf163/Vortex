using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using Vortex.NaniExtensions.NaniScriptLinks.Editor.Model;
using Vortex.NaniExtensions.NaniScriptLinks.Editor.Sources;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.NaniExtensions.NaniScriptLinks.Editor.DataTests
{
    /// <summary>
    /// Связи сценариев Naninovel в Data Tests: сироты, неиспользуемые метки, битые ссылки, проблемы сборки и
    /// ненужные исключения. Пересобирает карту окна <c>Nani Script Links</c> (<see cref="LinkIndexBuilder"/>) и
    /// переносит его анализ (<see cref="LinkAnalysis"/>) в отчёт; исключения окна продолжают действовать.
    /// </summary>
    /// <remarks>
    /// Каждый сценарий реестра без нарушений — находка «OK». Сирота и неиспользуемая метка — предупреждения
    /// (бывают осознанными: такие закрываются исключением окна или подтверждённым отклонением), битая ссылка —
    /// ошибка.
    /// </remarks>
    public sealed class ScriptLinksCheck : IDataCheck
    {
        public const string CheckId = "nani-script-links";

        private const string CategoryOk = "ok";
        private const string CategoryOrphan = "orphan";
        private const string CategoryUnusedLabel = "unused-label";
        private const string CategoryBroken = "broken-link";
        private const string CategoryProblem = "problem";
        private const string CategoryStaleExclusion = "stale-exclusion";

        private const string SettingsPath = "ProjectSettings/NaniScriptLinks.asset";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryOrphan, "Сирота", FindingSeverity.Warning),
            new(CategoryUnusedLabel, "Неиспользуемая метка", FindingSeverity.Warning),
            new(CategoryBroken, "Битая ссылка", FindingSeverity.Error),
            new(CategoryProblem, "Проблема сборки", FindingSeverity.Warning),
            new(CategoryStaleExclusion, "Ненужное исключение", FindingSeverity.Warning),
        };

        public string Id => CheckId;

        public string Title => "Nani Script Links";

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            if (!LinkIndexBuilder.Rebuild())
                throw new OperationCanceledException();

            var index = LinkIndex.Current;
            var analysis = LinkAnalysis.Get();
            var findings = new List<CheckFinding>();

            var orphans = new HashSet<string>(analysis.Orphans.Select(s => s.Path), StringComparer.Ordinal);
            foreach (var script in index.Scripts.Values.OrderBy(s => s.Path, StringComparer.Ordinal))
            {
                var location = new FindingLocation(script.AssetPath, 0, script.Path, string.Empty, script.Path);
                findings.Add(orphans.Contains(script.Path)
                    ? new CheckFinding(location, script.Path, null, CategoryOrphan,
                        "нет входящих связей извне: не запускается квестом, настройками Naninovel и другим сценарием")
                    : new CheckFinding(location, script.Path, null, CategoryOk,
                        $"входящих связей извне: {script.ExternalIncoming.Count}"));
            }

            foreach (var label in analysis.UnusedLabels)
            {
                var assetPath = index.Scripts.TryGetValue(label.ScriptPath, out var script) ? script.AssetPath : SettingsPath;
                findings.Add(new CheckFinding(
                    new FindingLocation(assetPath, 0, label.ScriptPath, label.Name, label.ScriptPath, label.Lines[0]),
                    label.Key, null, CategoryUnusedLabel, "на метку не ведёт ни один переход"));
            }

            foreach (var broken in index.Broken)
                findings.Add(new CheckFinding(ToLocation(broken.Location, broken.Target), broken.Target, null,
                    CategoryBroken, $"{KindTitle(broken.Kind)}: {broken.Message}"));

            foreach (var problem in index.Problems)
                findings.Add(new CheckFinding(ToLocation(problem.Location, string.Empty), null, null, CategoryProblem,
                    problem.Message));

            foreach (var stale in analysis.StaleExclusions)
                findings.Add(new CheckFinding(
                    new FindingLocation(SettingsPath, 0, "Исключения", stale.Exclusion.target, "NaniScriptLinks"),
                    stale.Exclusion.target, null, CategoryStaleExclusion, stale.Message));

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, index.Scripts.Count, 0);
        }

        [MenuItem(DataTestsMenu.Root + "Nani Script Links", false, DataTestsMenu.ChecksPriority + 40)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<ScriptLinksCheck>();

        private static FindingLocation ToLocation(LinkLocation location, string field)
        {
            switch (location)
            {
                case ScriptLocation script:
                    return new FindingLocation(Path(script.AssetPath), 0, script.ScriptPath, field, script.ScriptPath,
                        script.Line);
                case QuestLocation quest:
                    return new FindingLocation(Path(quest.AssetPath), 0, $"квест {quest.QuestName}",
                        string.IsNullOrEmpty(field) ? quest.Detail : field, quest.QuestName);
                default:
                    return new FindingLocation(Path(location?.AssetPath), 0, location?.Describe() ?? string.Empty,
                        field, location?.Describe());
            }
        }

        /// <summary>Место без файла (пресеты квестов не найдены) — находка привязывается к настройкам окна.</summary>
        private static string Path(string assetPath) => string.IsNullOrEmpty(assetPath) ? SettingsPath : assetPath;

        private static string KindTitle(BrokenKind kind) => kind switch
        {
            BrokenKind.NoScript => "нет сценария",
            BrokenKind.NoLabel => "нет метки",
            BrokenKind.CaseMismatch => "регистр",
            BrokenKind.DuplicateLabel => "дубль метки",
            BrokenKind.MissingAsset => "удалён ассет",
            _ => kind.ToString()
        };
    }
}
