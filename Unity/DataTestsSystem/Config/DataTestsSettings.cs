using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;

namespace Vortex.Unity.DataTestsSystem.Config
{
    /// <summary>
    /// Общие настройки проверок данных: исключённые папки и журнал подтверждённых отклонений.
    /// Хранятся в <c>ProjectSettings/DataTestsSettings.asset</c> (в контроле версий, общие для команды);
    /// редактируются на странице <c>Project Settings → Vortex/Data Tests/Settings</c>.
    /// </summary>
    /// <remarks>
    /// Список отклонений меняет только <see cref="Controllers.DataTestsController"/>; каждое изменение сразу
    /// сохраняется на диск.
    /// </remarks>
    [UnityEditor.FilePath("ProjectSettings/DataTestsSettings.asset",
        UnityEditor.FilePathAttribute.Location.ProjectFolder)]
    public sealed class DataTestsSettings : ScriptableSingleton<DataTestsSettings>
    {
        [SerializeField, LabelText("Исключённые папки")]
        [Tooltip("Папки, файлы в которых проверки не просматривают (вместе с подпапками).")]
        [ListDrawerSettings(DefaultExpandedState = true, ShowFoldout = false)]
        private DefaultAsset[] excludedFolders = new DefaultAsset[0];

        // Журнал ведут кнопки окна Data Tests; на странице настроек не показывается.
        [SerializeField, HideInInspector] private List<IgnoredFinding> ignored = new();

        /// <summary>Подтверждённые отклонения всех проверок.</summary>
        public IReadOnlyList<IgnoredFinding> Ignored => ignored;

        /// <summary>
        /// Пути исключённых папок с завершающим «/».
        /// </summary>
        /// <exception cref="InvalidOperationException">В списке пустой слот или не папка.</exception>
        public IReadOnlyList<string> GetExcludedFolderPrefixes()
        {
            var result = new List<string>(excludedFolders.Length);
            for (var i = 0; i < excludedFolders.Length; i++)
            {
                var path = AssetDatabase.GetAssetPath(excludedFolders[i]);
                if (!AssetDatabase.IsValidFolder(path))
                    throw new InvalidOperationException(
                        $"[DataTestsSettings] excludedFolders[{i}]: ожидается папка, получено «{path}».");
                result.Add(path.TrimEnd('/') + "/");
            }

            return result;
        }

        /// <summary>Сохранить на диск (после правки на странице настроек).</summary>
        internal void SaveToDisk() => Save(true);

        /// <summary>Добавить отклонение; повтор по той же проверке и ключу заменяет запись.</summary>
        internal void AddIgnored(IgnoredFinding entry)
        {
            RemoveIgnored(entry.CheckId, entry.Key);
            ignored.Add(entry);
        }

        /// <summary>Убрать отклонение; true — запись была.</summary>
        internal bool RemoveIgnored(string checkId, string key) =>
            ignored.RemoveAll(e => e.CheckId == checkId && e.Key == key) > 0;

        /// <summary>Заменить запись по индексу (смена признака «устарело»).</summary>
        internal void ReplaceIgnored(int index, IgnoredFinding entry) => ignored[index] = entry;
    }
}
