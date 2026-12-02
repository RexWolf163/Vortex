#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Naninovel;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.NaniExtensions.QuestSystem.Logics
{
    /// <summary>
    /// Путь сценария в логике квеста, только редактор. Самопроверка (Data Tests → Self Checks, через владельца —
    /// <c>QuestPreset</c>): заданный путь обязан вести в существующий сценарий. Поиск: кнопка «Find» у поля выделяет
    /// ассет сценария в окне Project. Сценарий ищется файлом <c>{ScenarioRoot}/{путь}.nani</c> — по тем же файлам
    /// Naninovel строит реестр; путь сверяется с регистром, как его сверяет реестр в сборке.
    /// </summary>
    internal static class NaniScriptPathCheck
    {
        /// <summary>
        /// Выделить ассет сценария <paramref name="scriptPath"/> в окне Project. Пусто — ничего; сценария нет —
        /// предупреждение в консоль
        /// </summary>
        public static void Find(string scriptPath)
        {
            if (string.IsNullOrEmpty(scriptPath))
                return;

            var assetPath = AssetPathOf(scriptPath);
            var script = AssetDatabase.LoadAssetAtPath<Script>(assetPath);
            if (script == null)
            {
                Debug.LogWarning($"Сценария «{scriptPath}» нет ({assetPath}) — удалён или переименован.");
                return;
            }

            Selection.activeObject = script;
            EditorGUIUtility.PingObject(script);
        }

        private static string AssetPathOf(string scriptPath) =>
            $"{Configuration.GetOrDefault<ScriptsConfiguration>().ScenarioRoot}/{scriptPath}.nani";

        /// <summary>
        /// Добавить ошибку, если <paramref name="scriptPath"/> задан, но сценария по нему нет («путь в пустоту») или
        /// он совпадает с существующим только без учёта регистра. Пустой путь не проверяется — его смысл решает логика.
        /// </summary>
        public static void AddIfMissing(List<SelfCheckIssue> issues, string field, string scriptPath)
        {
            if (string.IsNullOrEmpty(scriptPath))
                return;

            var assetPath = AssetPathOf(scriptPath);
            var script = AssetDatabase.LoadAssetAtPath<Script>(assetPath);
            if (script == null)
                issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error,
                    $"Путь в пустоту: сценария «{scriptPath}» нет ({assetPath}) — удалён или переименован."));
            else if (!string.Equals(script.Path, scriptPath, StringComparison.Ordinal))
                issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error,
                    $"Путь «{scriptPath}» отличается регистром от сценария «{script.Path}»: в редакторе найдётся, " +
                    "в сборке — нет."));
        }
    }
}
#endif
