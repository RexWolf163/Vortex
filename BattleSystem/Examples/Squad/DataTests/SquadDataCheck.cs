using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Examples.Character.Presets;
using Vortex.BattleSystem.Examples.Squad.Model;
using Vortex.BattleSystem.Examples.Squad.Quests;
using Vortex.NaniExtensions.QuestSystem.Logics;
using Vortex.Sdk.Quests;
using Vortex.Sdk.Quests.QuestsLogics;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.BattleSystem.Examples.Squad.DataTests
{
    /// <summary>
    /// Данные отряда: ссылки ступеней героев не замкнуты в круг, а между выдачей героя и сценарием в квесте стоит точка
    /// сохранения.
    /// </summary>
    /// <remarks>
    /// Находка есть на каждую ступень героя и на каждую выдачу. Ошибки самих ступеней, выдач и настроек называет раздел
    /// Self Checks. Пресеты в папках, исключённых из проверок, не видны.
    /// </remarks>
    public sealed class SquadDataCheck : IDataCheck
    {
        /// <summary>Идентификатор проверки</summary>
        public const string CheckId = "battle-examples-squad";

        private const string Ok = "ok";
        private const string StageLoop = "hero-stage-loop";
        private const string NoSavePoint = "hero-grant-no-save-point";

        private static readonly FindingCategory[] Categories =
        {
            new(Ok, "OK", FindingSeverity.Ok),
            new(StageLoop, "Ступени героя замкнуты в круг", FindingSeverity.Error),
            new(NoSavePoint, "Выдача героя без точки сохранения перед сценарием", FindingSeverity.Error)
        };

        /// <inheritdoc />
        public string Id => CheckId;

        /// <inheritdoc />
        public string Title => "Отряд";

        /// <inheritdoc />
        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var findings = new List<CheckFinding>();
            var characters = Load<ExampleCharacterPreset>(settings, progress);
            var quests = Load<QuestPreset>(settings, progress);
            CheckStages(characters, findings);
            CheckGrants(quests, findings);
            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings,
                characters.Count + quests.Count, 0);
        }

        /// <summary>Ошибка — на каждой ступени круга; ступени, которые в круг только ведут, сами не ошибочны</summary>
        private static void CheckStages(IReadOnlyList<ExampleCharacterPreset> characters, List<CheckFinding> findings)
        {
            var stages = new Dictionary<string, (string Name, string Next)>(StringComparer.Ordinal);
            foreach (var preset in characters)
            {
                var stage = ((ExampleCharacterDefinition)preset.GetData()).GetExtension<HeroStage>();
                if (stage != null)
                    stages[preset.GuidPreset] = (preset.name, stage.NextStage);
            }

            foreach (var preset in characters.Where(preset => stages.ContainsKey(preset.GuidPreset)))
            {
                var path = GetPath(preset.GuidPreset, stages);
                var names = string.Join(" → ", path.Select(guid => stages[guid].Name));
                var isLoop = stages[path[^1]].Next == preset.GuidPreset;
                findings.Add(new CheckFinding(Locate(preset, nameof(HeroStage)), preset.name, null,
                    isLoop ? StageLoop : Ok, isLoop ? $"{names} → {preset.name}" : names));
            }
        }

        /// <summary>Ступени вверх от заданной, пока есть куда идти и ступень не повторилась</summary>
        private static List<string> GetPath(string fromGuid, Dictionary<string, (string Name, string Next)> stages)
        {
            var path = new List<string>();
            for (var guid = fromGuid;
                 !string.IsNullOrEmpty(guid) && stages.ContainsKey(guid) && !path.Contains(guid);
                 guid = stages[guid].Next)
                path.Add(guid);
            return path;
        }

        private static void CheckGrants(IReadOnlyList<QuestPreset> quests, List<CheckFinding> findings)
        {
            foreach (var quest in quests)
                for (var i = 0; i < quest.Logics.Length; i++)
                {
                    if (quest.Logics[i] is not AddPawnForPlayer)
                        continue;

                    var problem = FindGrantProblem(quest.Logics, i);
                    findings.Add(new CheckFinding(Locate(quest, $"logic[{i}]"), quest.name, null,
                        problem == null ? Ok : NoSavePoint, problem));
                }
        }

        /// <summary>Чем плоха выдача; <c>null</c> — загрузка посреди сцены к ней не вернётся</summary>
        private static string FindGrantProblem(QuestLogic[] logics, int grant)
        {
            // Первое из двух после выдачи: точка сохранения или сценарий
            var next = logics.Skip(grant + 1).FirstOrDefault(logic =>
                logic is SavePoint or RunNaniScript or WaitStopNaniScript);
            if (next is RunNaniScript or WaitStopNaniScript)
                return $"между выдачей и {next.GetType().Name} нет {nameof(SavePoint)}: загрузка посреди сцены " +
                       "запустит квест с начала";

            // Загрузка продолжает квест с первой точки, у которой ключ совпал
            if (next is SavePoint point && logics.Take(grant).Any(logic => logic is SavePoint p && p.Key == point.Key))
                return $"ключ {point.Key} у {nameof(SavePoint)} после выдачи уже занят точкой до неё: загрузка " +
                       "вернёт квест к выдаче";
            return null;
        }

        private static FindingLocation Locate(ScriptableObject preset, string property)
        {
            var path = AssetDatabase.GetAssetPath(preset);
            return new FindingLocation(path, 0, preset.name, property, path);
        }

        private static List<T> Load<T>(DataTestsSettings settings, ICheckProgress progress) where T : ScriptableObject
        {
            var paths = AssetDatabase.FindAssets($"t:{typeof(T).Name}").Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => !ProjectFiles.IsExcluded(path, settings))
                .OrderBy(path => path, StringComparer.Ordinal).ToList();
            var presets = new List<T>(paths.Count);
            foreach (var path in paths)
            {
                if (progress.Report(path, (float)presets.Count / paths.Count))
                    throw new OperationCanceledException();
                presets.Add(AssetDatabase.LoadAssetAtPath<T>(path));
            }

            return presets;
        }

        [MenuItem(DataTestsMenu.Root + "Battle Squad", false, DataTestsMenu.ChecksPriority + 63)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<SquadDataCheck>();
    }
}
