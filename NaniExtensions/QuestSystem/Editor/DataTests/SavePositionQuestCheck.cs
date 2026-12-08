using System;
using System.Collections.Generic;
using UnityEditor;
using Vortex.NaniExtensions.QuestSystem.Logics;
using Vortex.Sdk.Quests;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.NaniExtensions.QuestSystem.Editor.DataTests
{
    /// <summary>
    /// Квесты с сохранением позиции в сценарии: <see cref="RunNaniScript"/> с «сохранять позицию» обязан иметь в своём
    /// квесте после себя <see cref="WaitStopNaniScript"/>, ловящую его корень. Правило счёта — то же, что при запуске
    /// (<see cref="WaitStopNaniScript.FindCatchingOrdinal"/>).
    /// </summary>
    /// <remarks>
    /// Каждая логика с флагом — находка: «OK» с номером ловящей <c>WaitStop</c> или ошибка. Логика без пути
    /// пропускается — её ловит самопроверка <see cref="RunNaniScript"/>. Логики между запуском и ловящей
    /// <c>WaitStop</c> не проверяются.
    /// </remarks>
    public sealed class SavePositionQuestCheck : IDataCheck
    {
        public const string CheckId = "nani-save-position-quests";

        private const string CategoryOk = "ok";
        private const string CategoryNoCatching = "no-catching-waitstop";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryNoCatching, "Нет ловящей WaitStop", FindingSeverity.Error),
        };

        public string Id => CheckId;

        public string Title => "Nani: сохранение позиции (квесты)";

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var paths = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets($"t:{nameof(QuestPreset)}"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!ProjectFiles.IsExcluded(path, settings))
                    paths.Add(path);
            }

            paths.Sort(StringComparer.Ordinal);
            var findings = new List<CheckFinding>();
            int scanned = 0, skipped = 0;
            for (var p = 0; p < paths.Count; p++)
            {
                var path = paths[p];
                if (progress.Report(path, (float)p / paths.Count))
                    throw new OperationCanceledException();

                var preset = AssetDatabase.LoadAssetAtPath<QuestPreset>(path);
                if (preset == null || preset.Logics == null)
                {
                    skipped++;
                    continue;
                }

                scanned++;
                var logics = preset.Logics;
                for (var i = 0; i < logics.Length; i++)
                {
                    if (logics[i] is not RunNaniScript run || !run.SavePosition || string.IsNullOrEmpty(run.ScriptPath))
                        continue;

                    var location = new FindingLocation(path, 0, preset.name, $"logic[{i}]", path);
                    var ordinal = WaitStopNaniScript.FindCatchingOrdinal(logics, i, run.ScriptPath);
                    findings.Add(ordinal >= 0
                        ? new CheckFinding(location, run.ScriptPath, null, CategoryOk,
                            $"ловящая WaitStop — №{ordinal} среди WaitStop квеста")
                        : new CheckFinding(location, run.ScriptPath, null, CategoryNoCatching,
                            "после запуска с сохранением позиции нет WaitStopNaniScript с пустым путём или с этим " +
                            "путём и «ждать переходы» — позиция сохраняться не будет"));
                }
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, scanned, skipped);
        }

        [MenuItem(DataTestsMenu.Root + "Nani Save Position Quests", false, DataTestsMenu.ChecksPriority + 42)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<SavePositionQuestCheck>();
    }
}
