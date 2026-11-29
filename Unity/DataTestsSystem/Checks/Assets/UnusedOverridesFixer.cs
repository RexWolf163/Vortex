using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.Unity.DataTestsSystem.Checks.Assets
{
    /// <summary>
    /// Пакетное «Prefab → Remove Unused Overrides» по файлам находок: для каждого префаба или сцены — на всех
    /// внешних экземплярах префабов в файле, затем сохранение файла.
    /// </summary>
    /// <remarks>
    /// Гранулярность — файл: Unity чистит экземпляр целиком, отдельное переопределение не адресуется. Поэтому
    /// файл, где есть подтверждённое отклонение этой категории, пропускается целиком. Пропускаются и файлы,
    /// открытые с несохранёнными изменениями (сцена или режим префаба): сохранение записало бы чужие правки.
    /// </remarks>
    internal static class UnusedOverridesFixer
    {
        public const string Description =
            "Для каждого префаба и сцены из находок: встроенное «Prefab → Remove Unused Overrides» на всех " +
            "экземплярах префабов в файле, затем сохранение файла. Unity удаляет и переопределения свойств, " +
            "которых больше нет в исходнике.\n\nПропускаются файлы с подтверждёнными отклонениями этой категории " +
            "и файлы, открытые с несохранёнными изменениями.";

        public static string Fix(IReadOnlyList<CheckFinding> findings, IReadOnlyList<CheckFinding> ignored,
            ICheckProgress progress)
        {
            var protectedPaths = new HashSet<string>(StringComparer.Ordinal);
            foreach (var finding in ignored)
                protectedPaths.Add(finding.Location.AssetPath);

            var paths = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var finding in findings)
                paths.Add(finding.Location.AssetPath);

            int files = 0, removed = 0, failed = 0;
            var skipped = new List<string>();
            var i = 0;
            foreach (var path in paths)
            {
                if (progress.Report(path, (float)i++ / paths.Count))
                    throw new OperationCanceledException();

                if (protectedPaths.Contains(path))
                {
                    skipped.Add($"{path} — есть подтверждённые отклонения");
                    continue;
                }

                try
                {
                    var isScene = path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase);
                    var count = isScene ? FixScene(path, out var reason) : FixPrefab(path, out reason);
                    if (reason != null)
                    {
                        skipped.Add($"{path} — {reason}");
                        continue;
                    }

                    files++;
                    removed += count;
                }
                catch (Exception exception)
                {
                    failed++;
                    Debug.LogException(exception);
                    skipped.Add($"{path} — ошибка: {exception.Message}");
                }
            }

            var summary = $"файлов исправлено {files}, переопределений удалено {removed}";
            if (failed > 0)
                summary += $", ошибок {failed}";
            if (skipped.Count > 0)
                summary += $"; пропущено {skipped.Count}:\n" + string.Join("\n", skipped);
            return summary;
        }

        /// <returns>Сколько переопределений свойств удалено.</returns>
        /// <param name="skipReason">Не null — файл пропущен по этой причине.</param>
        private static int FixPrefab(string path, out string skipReason)
        {
            skipReason = null;
            if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                skipReason = "не префаб и не сцена";
                return 0;
            }

            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.assetPath == path && stage.scene.isDirty)
            {
                skipReason = "открыт в режиме префаба с несохранёнными изменениями";
                return 0;
            }

            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var removed = RemoveUnused(root.GetComponentsInChildren<Transform>(true));
                if (removed > 0)
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                return removed;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <returns>Сколько переопределений свойств удалено.</returns>
        /// <param name="skipReason">Не null — файл пропущен по этой причине.</param>
        private static int FixScene(string path, out string skipReason)
        {
            skipReason = null;
            var scene = SceneManager.GetSceneByPath(path);
            var wasLoaded = scene.IsValid() && scene.isLoaded;
            if (wasLoaded && scene.isDirty)
            {
                skipReason = "сцена открыта с несохранёнными изменениями";
                return 0;
            }

            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

            try
            {
                var transforms = new List<Transform>();
                foreach (var go in scene.GetRootGameObjects())
                    transforms.AddRange(go.GetComponentsInChildren<Transform>(true));

                var removed = RemoveUnused(transforms);
                if (removed > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene))
                        throw new InvalidOperationException($"Не удалось сохранить сцену {path}.");
                }

                return removed;
            }
            finally
            {
                if (!wasLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>
        /// Remove Unused Overrides на всех внешних экземплярах среди объектов. Переопределения хранит файл,
        /// где экземпляр внешний; вложенные экземпляры принадлежат своим префабам.
        /// </summary>
        /// <returns>На сколько уменьшилось число переопределений свойств.</returns>
        private static int RemoveUnused(IReadOnlyList<Transform> transforms)
        {
            var instances = new List<GameObject>();
            var before = 0;
            foreach (var transform in transforms)
            {
                var go = transform.gameObject;
                if (!PrefabUtility.IsOutermostPrefabInstanceRoot(go))
                    continue;

                instances.Add(go);
                before += PrefabUtility.GetPropertyModifications(go)?.Length ?? 0;
            }

            if (instances.Count == 0)
                return 0;

            PrefabUtility.RemoveUnusedOverrides(instances.ToArray(), InteractionMode.AutomatedAction);

            var after = 0;
            foreach (var go in instances)
                after += PrefabUtility.GetPropertyModifications(go)?.Length ?? 0;
            return before - after;
        }
    }
}
