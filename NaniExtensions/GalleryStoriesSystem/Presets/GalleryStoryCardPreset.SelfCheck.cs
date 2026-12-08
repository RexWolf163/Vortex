#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Naninovel;
using Sirenix.OdinInspector;
using UnityEditor;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.NaniExtensions.GalleryStoriesSystem.Presets
{
    /// <summary>
    /// Редакторная часть шаблона сюжетной карточки: статус пути сценария под полем в инспекторе (пуст / найден / не
    /// найден) и самопроверка для тестов данных — из одного источника.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Сценарий ищется файлом <c>{ScenarioRoot}/{путь}.nani</c> — по тем же файлам Naninovel строит реестр сценариев.
    /// Путь сверяется с учётом регистра, как его сверяет реестр в сборке: в редакторе путь с другим регистром найдётся,
    /// в сборке — нет.
    /// </para>
    /// <para>
    /// Только чтение, без кэша: удаление или переименование сценария видно сразу. Публичных свойств в этой части не
    /// добавлять — см. основной файл пресета.
    /// </para>
    /// </remarks>
    public sealed partial class GalleryStoryCardPreset : ISelfCheck
    {
        /// <inheritdoc />
        public IReadOnlyList<SelfCheckIssue> SelfCheck() => CheckScriptPath(scriptPath);

        /// <summary>Статус пути сценария под полем — на каждой перерисовке инспектора.</summary>
        [OnInspectorGUI, PropertyOrder(1)]
        private void DrawScriptPathStatus()
        {
            var issues = CheckScriptPath(scriptPath);
            if (issues.Count == 0)
            {
                EditorGUILayout.HelpBox($"Сценарий «{scriptPath}» найден.", MessageType.Info);
                return;
            }

            foreach (var issue in issues)
                EditorGUILayout.HelpBox(issue.Message,
                    issue.Kind == SelfCheckIssueKind.Error ? MessageType.Error : MessageType.Warning);
        }

        /// <summary>
        /// Единый источник статуса пути: пуст — ошибка; сценария нет или путь отличается регистром — ошибка; сценарий
        /// найден — пустой список.
        /// </summary>
        /// <remarks>
        /// У «не задан» и у «не найден» разные пути поля: подтверждённое отклонение одного не скрывает другое.
        /// </remarks>
        private static List<SelfCheckIssue> CheckScriptPath(string path)
        {
            var issues = new List<SelfCheckIssue>();
            if (string.IsNullOrEmpty(path))
            {
                issues.Add(new SelfCheckIssue(nameof(scriptPath), SelfCheckIssueKind.Error,
                    "Путь сценария не задан — карточка не запустит сюжет."));
                return issues;
            }

            var field = $"{nameof(scriptPath)}[{path}]";
            var assetPath = $"{Configuration.GetOrDefault<ScriptsConfiguration>().ScenarioRoot}/{path}.nani";
            var script = AssetDatabase.LoadAssetAtPath<Script>(assetPath);
            if (script == null)
                issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error,
                    $"Путь в пустоту: сценария «{path}» нет ({assetPath}) — удалён или переименован."));
            else if (!string.Equals(script.Path, path, StringComparison.Ordinal))
                issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error,
                    $"Путь «{path}» отличается регистром от сценария «{script.Path}»: в редакторе найдётся, в сборке — нет."));

            return issues;
        }
    }
}
#endif
