#if USING_NANINOVELL
using System;
using Naninovel;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.NaniExtensions.GalleryStoriesSystem.Models;
using Vortex.Unity.DatabaseSystem.Presets;
#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.NaniExtensions.GalleryStoriesSystem.Presets
{
    /// <summary>
    /// Пресет нарративной галлерейной карточки. Наследует базовые поля
    /// <c>RecordPreset&lt;T&gt;</c>: Guid, Name, Description, Icon (превью).
    ///
    /// Nani-скрипт хранится driver-нейтральной строкой пути (<see cref="scriptPath"/>), а не ссылкой на Script-ассет:
    /// ссылка после nani-выгрузки (<c>ScriptPlayer.ResetService()</c> обнуляет загруженный Script-инстанс) становится
    /// fake-null. Путь выбирается выпадашкой реестра сценариев Naninovel; кнопка «Find» рядом выделяет ассет
    /// сценария в окне Project.
    /// </summary>
    [CreateAssetMenu(fileName = "GalleryStoryPreset",
        menuName = "Database/Gallery/Story")]
    public class GalleryStoryPreset : RecordPreset<GalleryStoryModel>
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        // У InfoBox тип сообщения статичен (второй строковый аргумент — условие видимости), поэтому по боксу на статус
        [SerializeField, ResourcePopup(ScriptsConfiguration.DefaultPathPrefix)]
        // Имя метода строкой, не nameof: FindScript только в редакторе
        [InlineButton("FindScript", "Find", ShowIf = "@!string.IsNullOrEmpty(scriptPath)")]
        [InfoBox("$ScriptPathValidationMessage", InfoMessageType.Warning, "IsScriptPathEmpty")]
        [InfoBox("$ScriptPathValidationMessage", InfoMessageType.Info, "IsScriptPathFound")]
        [InfoBox("$ScriptPathValidationMessage", InfoMessageType.Error, "IsScriptPathMissing")]
        private string scriptPath;

        /// <summary>
        /// Путь nani-скрипта. Имя совпадает с <see cref="GalleryStoryModel.ScriptPath"/>: базовый
        /// <c>RecordPreset&lt;T&gt;.GetData()</c> копирует в модель публичные свойства пресета по имени.
        /// </summary>
        public string ScriptPath => scriptPath;

#if UNITY_EDITOR
        // Кнопка «Find» у поля: выделить ассет сценария в окне Project; не найден — предупреждение
        private void FindScript()
        {
            var found = FindScriptByPath(scriptPath);
            if (found == null)
            {
                Debug.LogWarning($"[GalleryStoryPreset] Сценария с Path '{scriptPath}' нет в проекте.", this);
                return;
            }

            UnityEditor.Selection.activeObject = found;
            UnityEditor.EditorGUIUtility.PingObject(found);
        }

        // ================= InfoBox validation =================

        // Кеш результата поиска: Odin пересчитывает условия и текст InfoBox на каждом проходе OnGUI,
        // поэтому поиск по проекту выполняется только при смене scriptPath, а не на каждую перерисовку.
        // Хранится имя найденного скрипта, а не ссылка — ссылку на Script не держим (см. описание класса).
        [NonSerialized] private string _checkedScriptPath;
        [NonSerialized] private string _foundScriptName;

        /// <summary>Имя nani-скрипта с Path == scriptPath, либо null, если не найден. Кешируется по scriptPath.</summary>
        private string FoundScriptName
        {
            get
            {
                if (_checkedScriptPath != scriptPath)
                {
                    _checkedScriptPath = scriptPath;
                    var found = FindScriptByPath(scriptPath);
                    _foundScriptName = found != null ? found.name : null;
                }

                return _foundScriptName;
            }
        }

        // Сообщение InfoBox — формируется в зависимости от текущего состояния scriptPath.
        // Динамически подставляется через "$-syntax" в атрибуте.
        private string ScriptPathValidationMessage
        {
            get
            {
                if (string.IsNullOrWhiteSpace(scriptPath))
                    return "Путь к скрипту не задан. Выберите сценарий в выпадашке Script Path.";

                var foundName = FoundScriptName;
                return foundName != null
                    ? $"OK: '{foundName}' (Path: '{scriptPath}')"
                    : $"Скрипт с Path '{scriptPath}' не найден в проекте. Проверьте, что nani-скрипт существует и его Path совпадает.";
            }
        }

        // Статус пути для выбора InfoBox: пусто (Warning) / найден (Info) / не найден (Error)
        private bool IsScriptPathEmpty => string.IsNullOrWhiteSpace(scriptPath);

        private bool IsScriptPathFound => !IsScriptPathEmpty && FoundScriptName != null;

        private bool IsScriptPathMissing => !IsScriptPathEmpty && FoundScriptName == null;

        /// <summary>Самопроверка для Data Tests: пустой путь — предупреждение, сценарий не найден — ошибка.</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            // Data Tests должны видеть актуальное состояние проекта, а не кеш инспектора
            _checkedScriptPath = null;
            _foundScriptName = null;

            var issues = new List<SelfCheckIssue>();
            if (IsScriptPathEmpty)
                issues.Add(new SelfCheckIssue(nameof(scriptPath), SelfCheckIssueKind.Warning,
                    ScriptPathValidationMessage));
            else if (IsScriptPathMissing)
                issues.Add(new SelfCheckIssue(nameof(scriptPath), SelfCheckIssueKind.Error,
                    ScriptPathValidationMessage));
            return issues;
        }

        /// <summary>
        /// Найти в проекте <see cref="Script"/>-ассет по <c>Path</c>. Editor-only, используется
        /// InfoBox-валидацией (через кеш <see cref="FoundScriptName"/>), <see cref="SelfCheck"/> и кнопкой «Find».
        /// Фильтр "t:Script" возвращает и все MonoScript (.cs) — тысячи файлов, поэтому
        /// кандидаты отсекаются по расширению .nani до загрузки ассета.
        /// </summary>
        private static Script FindScriptByPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;

            var guids = UnityEditor.AssetDatabase.FindAssets("t:Script");
            foreach (var guid in guids)
            {
                var assetPath = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (!assetPath.EndsWith(".nani", StringComparison.OrdinalIgnoreCase)) continue;

                var s = UnityEditor.AssetDatabase.LoadAssetAtPath<Script>(assetPath);
                if (s != null && s.Path == path) return s;
            }

            return null;
        }
#endif
    }
}
#endif