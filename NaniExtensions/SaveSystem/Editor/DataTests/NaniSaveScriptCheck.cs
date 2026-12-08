using System;
using System.Collections.Generic;
using Naninovel;
using Naninovel.Commands;
using UnityEditor;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.NaniExtensions.SaveSystem.Editor.DataTests
{
    /// <summary>
    /// Сценарии Naninovel для сохранения позиции: варианты одного выбора идут подряд и после набора стоит
    /// <c>@stop</c> (правило вёрстки); стабильные id <c>|#id|</c> и метки <c>meta:SAVE</c> уникальны в пределах
    /// сценария, метка не пустая. Разбор — общими правилами <see cref="NaniSaveScriptRules"/>, теми же, что у
    /// сохранения и загрузки позиции.
    /// </summary>
    /// <remarks>
    /// Проверяются все сценарии проекта, кроме исключённых папок: какие из них участвуют в сохранении позиции,
    /// статически не определить. Сценарий без нарушений — находка «OK». Дубль ключа — находка на каждое вхождение;
    /// «Исправить» (<see cref="NaniSaveScriptFixer"/>) меняет ключ у всех вхождений. «Первый вариант остаётся
    /// первым» не проверяется — граница вёрстки.
    /// </remarks>
    public sealed class NaniSaveScriptCheck : IFixableCheck
    {
        public const string CheckId = "nani-save-script";

        internal const string CategoryOk = "ok";
        internal const string CategoryChoiceGap = "choice-gap";
        internal const string CategoryChoiceNoStop = "choice-no-stop";
        internal const string CategoryDupId = "dup-id";
        internal const string CategoryDupSave = "dup-save";
        internal const string CategoryEmptySave = "empty-save";
        internal const string CategoryUnparsedMeta = "unparsed-meta";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryChoiceGap, "Варианты выбора не подряд", FindingSeverity.Error),
            new(CategoryChoiceNoStop, "Нет @stop после выбора", FindingSeverity.Error),
            new(CategoryDupId, "Дубль стабильного id", FindingSeverity.Error),
            new(CategoryDupSave, "Дубль метки SAVE", FindingSeverity.Error),
            new(CategoryEmptySave, "Пустая метка SAVE", FindingSeverity.Error),
            new(CategoryUnparsedMeta, "meta не разобран", FindingSeverity.Warning),
        };

        public string Id => CheckId;

        public string Title => "Nani: сохранение позиции (сценарии)";

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var files = ProjectFiles.Collect(new[] { ".nani" }, settings);
            files.Sort(StringComparer.Ordinal);
            var findings = new List<CheckFinding>();
            int scanned = 0, skipped = 0;
            for (var i = 0; i < files.Count; i++)
            {
                var path = files[i];
                if (progress.Report(path, (float)i / files.Count))
                    throw new OperationCanceledException();

                var script = AssetDatabase.LoadAssetAtPath<Script>(path);
                if (script == null)
                {
                    skipped++;
                    continue;
                }

                scanned++;
                var before = findings.Count;
                CheckScript(script, path, findings);
                if (findings.Count == before)
                    findings.Add(new CheckFinding(Location(script, path, string.Empty, 0), script.Path, null,
                        CategoryOk, "нарушений нет"));
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, scanned, skipped);
        }

        public bool CanFix(string categoryId) => categoryId switch
        {
            CategoryDupId => NaniSaveScriptFixer.StableIdentificationEnabled,
            CategoryDupSave or CategoryEmptySave => true,
            _ => false,
        };

        public string DescribeFix(string categoryId) => categoryId == CategoryDupId
            ? NaniSaveScriptFixer.DescribeIds
            : NaniSaveScriptFixer.DescribeLabels;

        public string Fix(string categoryId, IReadOnlyList<CheckFinding> findings, IReadOnlyList<CheckFinding> ignored,
            ICheckProgress progress) =>
            CanFix(categoryId)
                ? NaniSaveScriptFixer.Fix(categoryId, findings, ignored, progress)
                : $"Категория «{categoryId}» не исправляется.";

        [MenuItem(DataTestsMenu.Root + "Nani Save Position Scripts", false, DataTestsMenu.ChecksPriority + 41)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<NaniSaveScriptCheck>();

        private static void CheckScript(Script script, string path, List<CheckFinding> findings)
        {
            var commands = script.Playlist;
            var ids = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            var labels = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            int choiceSets = 0, emptyLabels = 0, unparsed = 0;

            for (var i = 0; i < commands.Count; i++)
            {
                var command = commands[i];
                var line = command.PlaybackSpot.LineNumber;

                if (command is AddChoice
                    && NaniSaveScriptRules.TryGetChoiceSet(commands, i, out var first, out var last, out var stop)
                    && first == i)
                {
                    choiceSets++;
                    if (stop < 0)
                        AddChoiceFinding(script, path, commands, first, last, choiceSets, findings);
                }

                foreach (var id in NaniSaveScriptRules.GetStableIds(command))
                    Occur(ids, id, line);

                switch (NaniSaveScriptRules.ReadSaveLabel(command, out var label))
                {
                    case NaniSaveMetaLabelState.Label:
                        Occur(labels, label, line);
                        break;
                    case NaniSaveMetaLabelState.Empty:
                        emptyLabels++;
                        findings.Add(new CheckFinding(Location(script, path, $"SAVE=[{emptyLabels}]", line),
                            string.Empty, null, CategoryEmptySave,
                            "пустая метка SAVE: позиция на этой команде не сохранится"));
                        break;
                    case NaniSaveMetaLabelState.Unparsed:
                        unparsed++;
                        findings.Add(new CheckFinding(Location(script, path, $"meta[{unparsed}]", line),
                            string.Empty, null, CategoryUnparsedMeta,
                            "значение meta — не простой текст: метку SAVE статически не прочитать"));
                        break;
                }
            }

            AddDuplicates(script, path, ids, "#", CategoryDupId, findings);
            AddDuplicates(script, path, labels, "SAVE=", CategoryDupSave, findings);
        }

        private static void AddChoiceFinding(Script script, string path, IReadOnlyList<Command> commands, int first,
            int last, int setNumber, List<CheckFinding> findings)
        {
            var level = commands[first].Indent;
            var gap = false;
            for (var k = NaniSaveScriptRules.NextOnLevel(commands, last, level);
                 k >= 0 && commands[k] is not Stop;
                 k = NaniSaveScriptRules.NextOnLevel(commands, k, level))
                if (commands[k] is AddChoice)
                {
                    gap = true;
                    break;
                }

            var firstIds = NaniSaveScriptRules.GetStableIds(commands[first]);
            var field = firstIds.Count > 0 ? $"@choice#{firstIds[0]}" : $"@choice[{setNumber}]";
            var line = commands[first].PlaybackSpot.LineNumber;
            findings.Add(gap
                ? new CheckFinding(Location(script, path, field, line), field, null, CategoryChoiceGap,
                    "варианты одного выбора разорваны другой командой того же уровня; условия — через if: у @choice")
                : new CheckFinding(Location(script, path, field, line), field, null, CategoryChoiceNoStop,
                    "сразу после набора вариантов нет @stop того же уровня"));
        }

        private static void AddDuplicates(Script script, string path, Dictionary<string, List<int>> occurrences,
            string prefix, string categoryId, List<CheckFinding> findings)
        {
            foreach (var pair in occurrences)
            {
                if (pair.Value.Count < 2)
                    continue;
                for (var n = 0; n < pair.Value.Count; n++)
                    findings.Add(new CheckFinding(Location(script, path, $"{prefix}{pair.Key}[{n + 1}]", pair.Value[n]),
                        pair.Key, null, categoryId, $"ключ «{pair.Key}» встречается в сценарии {pair.Value.Count} раз"));
            }
        }

        private static void Occur(Dictionary<string, List<int>> occurrences, string key, int line)
        {
            if (!occurrences.TryGetValue(key, out var lines))
                occurrences[key] = lines = new List<int>();
            lines.Add(line);
        }

        private static FindingLocation Location(Script script, string path, string field, int line) =>
            new(path, 0, script.Path, field, script.Path, line);
    }
}
