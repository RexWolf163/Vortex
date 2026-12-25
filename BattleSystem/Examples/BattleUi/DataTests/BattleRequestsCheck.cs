using System;
using System.Collections.Generic;
using System.Linq;
using Vortex.BattleSystem.Examples.BattleUi.Config;
using Vortex.BattleSystem.Examples.BattleUi.Editor;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battlefields.Settings;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Examples.Character.Presets;
using Vortex.BattleSystem.Examples.EnemySquads.Settings;
using Vortex.BattleSystem.Examples.Squad.Model;

namespace Vortex.BattleSystem.Examples.BattleUi.DataTests
{
    /// <summary>
    /// Бои сценариев (<c>@battle {отряд} field:{поле}</c>): отряд и поле есть в настройках, а у каждого, кто может выйти в
    /// такой бой, есть префаб пешки. Выйти могут участники вызванных отрядов и герои
    /// </summary>
    internal static class BattleRequestsCheck
    {
        internal static void Run(GameBattleCheckRun run)
        {
            var requests = BattleCommandRequests.Collect();
            var squads = ReadSquads(run);
            CheckIds(run, requests.Pools, squads.Keys, "отряд", "Отряда");
            CheckIds(run, requests.Fields, ReadKeys(run.Load<BattleSystemBattlefieldsSettings>(), "battlefields")
                .Select(field => field.FindPropertyRelative("key").stringValue), "field", "Поля");
            CheckPrefabs(run, requests.Pools.Ids.Keys.Where(squads.ContainsKey).ToDictionary(key => key,
                key => squads[key]));
        }

        private static void CheckIds(GameBattleCheckRun run, BattleCommandRequests.Requests requests,
            IEnumerable<string> known, string parameter, string title)
        {
            foreach (var spot in requests.Missing)
                run.Add(spot.Path, spot.Line, parameter, string.Empty, GameBattleCheckRun.EmptyRequest);
            foreach (var spot in requests.Dynamic)
                run.Add(spot.Path, spot.Line, parameter, string.Empty, GameBattleCheckRun.DynamicRequest,
                    "какое значение придёт, без запуска не узнать");

            var keys = known.ToHashSet(StringComparer.Ordinal);
            foreach (var (id, spots) in requests.Ids)
            foreach (var spot in spots)
                if (keys.Contains(id))
                    run.Add(spot.Path, spot.Line, parameter, id, GameBattleCheckRun.Ok);
                else
                    run.Add(spot.Path, spot.Line, parameter, id, GameBattleCheckRun.NoRequested,
                        $"{title} «{id}» нет в настройках: бой не начнётся");
        }

        /// <param name="run">Прогон</param>
        /// <param name="squads">Вызванные отряды: ключ → guid участников</param>
        private static void CheckPrefabs(GameBattleCheckRun run, Dictionary<string, List<string>> squads)
        {
            var known = ReadPrefabs(run);
            foreach (var character in run.Load<ExampleCharacterPreset>())
            {
                var guid = character.GuidPreset;
                var fights = squads.Where(squad => squad.Value.Contains(guid)).Select(squad => squad.Key).ToList();
                var isHero = ((ExampleCharacterDefinition)character.GetData()).GetExtension<HeroStage>() != null;
                if (fights.Count == 0 && !isHero)
                    continue;
                if (known.Contains(guid))
                    run.Add(character, "prefab", GameBattleCheckRun.Ok);
                else
                    run.Add(character, "prefab", GameBattleCheckRun.NoPrefab, "бой с ним не начнётся: " +
                        (isHero ? "герой" : $"отряды {string.Join(", ", fights)}"));
            }
        }

        /// <summary>
        /// Персонажи с префабом — из тех списков <see cref="PrefabBinder"/>, которые бой найдёт по своему label
        /// </summary>
        private static HashSet<string> ReadPrefabs(GameBattleCheckRun run)
        {
            var label = BattleSystemBattleUiSettings.Load().PawnPrefabLabel;
            var addressables = AddressableAssetSettingsDefaultObject.Settings;
            return run.Load<PrefabBinder>()
                .Where(binder => addressables.FindAssetEntry(
                    AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(binder)), true)?.labels
                    .Contains(label) == true)
                .SelectMany(binder => binder.List)
                .Where(bind => bind.Prefab.editorAsset != null)
                .Select(bind => bind.Id).ToHashSet(StringComparer.Ordinal);
        }

        private static Dictionary<string, List<string>> ReadSquads(GameBattleCheckRun run)
        {
            var squads = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var squad in ReadKeys(run.Load<BattleSystemEnemySquadsSettings>(), "squads"))
            {
                var members = squad.FindPropertyRelative("members");
                // Повтор ключа называет самопроверка настроек; бой берёт первый отряд
                squads.TryAdd(squad.FindPropertyRelative("key").stringValue, Enumerable.Range(0, members.arraySize)
                    .Select(i => members.GetArrayElementAtIndex(i).FindPropertyRelative("character").stringValue)
                    .ToList());
            }

            return squads;
        }

        private static IEnumerable<SerializedProperty> ReadKeys(IEnumerable<ScriptableObject> assets, string list)
        {
            foreach (var asset in assets)
            {
                var entries = new SerializedObject(asset).FindProperty(list);
                for (var i = 0; i < entries.arraySize; i++)
                    yield return entries.GetArrayElementAtIndex(i);
            }
        }
    }
}
