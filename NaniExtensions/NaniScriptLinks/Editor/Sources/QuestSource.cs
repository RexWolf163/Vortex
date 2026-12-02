using System;
using System.Collections.Generic;
using Vortex.NaniExtensions.NaniScriptLinks.Editor.Model;
#if USING_VORTEX_QUESTS
using System.IO;
using UnityEditor;
using UnityEngine;
#endif

namespace Vortex.NaniExtensions.NaniScriptLinks.Editor.Sources
{
    /// <summary>
    /// Источник «квесты Vortex». Обходит все пресеты квестов проекта через сериализованные данные, включая вложенные
    /// объекты. Связь-запуск даёт каждый объект, реализующий <see cref="INaniScriptLaunch"/>; остальные (в т.ч. те, что
    /// только ссылаются на сценарий) пропускаются. Пустой путь — проблема «сценарий не назначен»; путь, которого нет
    /// в реестре, разрешается общим порядком — битая ссылка «нет сценария».
    ///
    /// Подключается только при <c>USING_VORTEX_QUESTS</c>; ссылки на сборку квестов нет — пресеты ищутся по имени типа.
    /// </summary>
    internal static class QuestSource
    {
#if USING_VORTEX_QUESTS
        public static bool Enabled => true;

        /// <summary>Тип пресета квеста для поиска ассетов (<c>Vortex.Sdk.Quests.QuestPreset</c>)</summary>
        private const string PresetFilter = "t:QuestPreset";

        /// <summary>
        /// Собрать запуски всех пресетов. Возвращает число просмотренных пресетов; -1 — сборку отменили.
        /// <paramref name="progress"/> получает долю и путь и возвращает true для отмены.
        /// </summary>
        public static int Collect(List<ScriptLink> links, List<BrokenLink> broken, List<BuildProblem> problems,
            Func<float, string, bool> progress)
        {
            var guids = AssetDatabase.FindAssets(PresetFilter);
            // Квесты включены, а пресетов нет — почти наверняка переименован тип: молча отдать пустой источник нельзя,
            // иначе все сценарии квестов уедут в сироты
            if (guids.Length == 0)
                problems.Add(new BuildProblem(
                    $"Пресеты квестов не найдены ({PresetFilter}) — переименован тип пресета? Запуски квестов не собраны",
                    new AssetLocation(string.Empty, "квесты Vortex")));

            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (progress(i / (float)guids.Length, path))
                    return -1;
                try
                {
                    CollectPreset(path, links, broken, problems);
                }
                catch (Exception e)
                {
                    problems.Add(new BuildProblem($"Пресет не обойдён: {e.Message}", new AssetLocation(path)));
                }
            }

            return guids.Length;
        }

        private static void CollectPreset(string path, List<ScriptLink> links, List<BrokenLink> broken,
            List<BuildProblem> problems)
        {
            var preset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (preset == null)
            {
                problems.Add(new BuildProblem("Пресет квеста не загружен", new AssetLocation(path)));
                return;
            }

            var questName = Path.GetFileNameWithoutExtension(path);
            if (SerializationUtility.HasManagedReferencesWithMissingTypes(preset))
                foreach (var missing in SerializationUtility.GetManagedReferencesWithMissingTypes(preset))
                    problems.Add(new BuildProblem(
                        $"Битая ссылка на тип {missing.namespaceName}.{missing.className} ({missing.assemblyName}) — " +
                        "запуски из этого объекта не видны", new QuestLocation(path, questName, null)));

            using var serialized = new SerializedObject(preset);
            var property = serialized.GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ManagedReference ||
                    property.managedReferenceValue is not INaniScriptLaunch launch)
                    continue;

                var location = new QuestLocation(path, questName,
                    $"{launch.GetType().Name} ({property.propertyPath})");
                var scriptPath = launch.ScriptPath;
                if (!string.IsNullOrEmpty(scriptPath))
                    links.Add(new ScriptLink(LinkSource.Quest, null, scriptPath, null, launch.GetType().Name, location));
                else
                    problems.Add(new BuildProblem("Логика-запуск без сценария — сценарий не назначен", location));
            }
        }
#else
        public static bool Enabled => false;

        public static int Collect(List<ScriptLink> links, List<BrokenLink> broken, List<BuildProblem> problems,
            Func<float, string, bool> progress) => 0;
#endif
    }
}
