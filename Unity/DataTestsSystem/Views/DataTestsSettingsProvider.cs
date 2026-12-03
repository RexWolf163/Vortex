using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.Unity.DataTestsSystem.Views
{
    /// <summary>
    /// Раздел <c>Project Settings → Vortex/Data Tests</c>:
    /// <list type="bullet">
    /// <item>главная страница — проверки столбиком: иконка состояния, название, итог последнего прогона,
    /// кнопки «Запустить» и «Отчёт» (окно Data Tests на этой проверке);</item>
    /// <item>подстраница <c>Settings</c> — <see cref="DataTestsSettings"/> (<c>ProjectSettings</c>): исключённые
    /// папки и число подтверждённых отклонений.</item>
    /// </list>
    /// Состояние: серое — не запускалась в этой сессии; зелёное — нет ни одной строки с проблемой (кроме
    /// подтверждённых); жёлтое — только предупреждения; красное — есть ошибки.
    /// Страница только отображает: запуск — в <see cref="DataTestsController"/>.
    /// </summary>
    internal sealed class DataTestsSettingsProvider : SettingsProvider
    {
        private const string RootPath = "Project/Vortex/Data Tests";

        /// <summary>Путь подстраницы настроек.</summary>
        internal const string SettingsPath = RootPath + "/Settings";

        private static readonly Color NotRunColor = new(0.55f, 0.55f, 0.55f);
        private static readonly Color OkColor = new(0.45f, 0.8f, 0.45f);
        private static readonly Color WarningColor = new(0.95f, 0.75f, 0.25f);
        private static readonly Color ErrorColor = new(0.95f, 0.35f, 0.35f);

        private readonly bool _settingsPage;
        private PropertyTree _settingsTree;

        // Настройки в том виде, в каком они последний раз записаны на диск страницей; null — ещё не записывались.
        // Сохранение — по отличию от него, а не по сигналу «изменилось» из Odin: значение, выбранное пикером объекта
        // или перетаскиванием в список, приходит отдельным событием, и этот сигнал не поднимался — правка жила до
        // перезапуска редактора
        private string _savedState;

        private DataTestsSettingsProvider(string path, bool settingsPage) : base(path, SettingsScope.Project)
        {
            _settingsPage = settingsPage;
        }

        [SettingsProvider]
        private static SettingsProvider CreateRoot() =>
            new DataTestsSettingsProvider(RootPath, false)
            {
                keywords = new[] { "vortex", "data", "tests", "check", "validation", "addressables", "localization" }
            };

        [SettingsProvider]
        private static SettingsProvider CreateSettings() =>
            new DataTestsSettingsProvider(SettingsPath, true)
            {
                keywords = new[] { "vortex", "data", "tests", "excluded", "folders", "ignored" }
            };

        public override void OnActivate(string searchContext, VisualElement rootElement)
        {
            DataTestsController.OnReportChanged += HandleChanged;
            DataTestsController.OnIgnoredChanged += Repaint;
        }

        public override void OnDeactivate()
        {
            DataTestsController.OnReportChanged -= HandleChanged;
            DataTestsController.OnIgnoredChanged -= Repaint;
            if (_settingsPage && _settingsTree != null)
                SaveIfChanged(DataTestsController.LoadSettings());
            _settingsTree?.Dispose();
            _settingsTree = null;
        }

        /// <summary>Записать настройки на диск, если они отличаются от последнего записанного состояния.</summary>
        private void SaveIfChanged(DataTestsSettings settings)
        {
            var state = EditorJsonUtility.ToJson(settings);
            if (state == _savedState)
                return;

            settings.SaveToDisk();
            _savedState = state;
        }

        private void HandleChanged(string _) => Repaint();

        public override void OnGUI(string searchContext)
        {
            EditorGUILayout.Space();
            if (_settingsPage)
                DrawSettingsPage();
            else
                DrawChecksPage();
        }

        #region Checks page

        private static void DrawChecksPage()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Запустить все", GUILayout.Width(140)))
                    EditorApplication.delayCall += DataTestsController.RunAll;
                if (GUILayout.Button("Окно Data Tests", GUILayout.Width(140)))
                    DataTestsWindow.Open(null);
                GUILayout.FlexibleSpace();
            }

            EditorGUILayout.Space();

            var checks = DataTestsController.GetChecks();
            if (checks.Count == 0)
            {
                EditorGUILayout.HelpBox("Проверок не найдено.", MessageType.Info);
                return;
            }

            foreach (var check in checks)
                DrawCheckRow(check);
        }

        private static void DrawCheckRow(IDataCheck check)
        {
            var report = DataTestsController.GetReport(check.Id);
            var statistics = report != null ? DataTestsController.GetStatistics(report) : null;

            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                var dot = GUILayoutUtility.GetRect(16f, 18f, GUILayout.Width(16f));
                DrawStatusDot(dot, statistics);

                using (new EditorGUILayout.VerticalScope())
                {
                    EditorGUILayout.LabelField(check.Title, EditorStyles.boldLabel);
                    EditorGUILayout.LabelField(Summary(report, statistics), EditorStyles.miniLabel);
                }

                if (GUILayout.Button("Запустить", GUILayout.Width(90), GUILayout.Height(32)))
                    EditorApplication.delayCall += () => DataTestsController.Run(check);
                using (new EditorGUI.DisabledScope(report == null))
                {
                    if (GUILayout.Button("Отчёт", GUILayout.Width(70), GUILayout.Height(32)))
                        DataTestsWindow.Open(check.Id);
                }
            }
        }

        private static void DrawStatusDot(Rect rect, CheckStatistics statistics)
        {
            var color = statistics == null ? NotRunColor
                : statistics.Errors > 0 ? ErrorColor
                : statistics.Warnings > 0 ? WarningColor
                : OkColor;
            var tooltip = statistics == null ? "Не запускалась в этой сессии редактора"
                : statistics.Errors > 0 ? "Есть ошибки"
                : statistics.Warnings > 0 ? "Есть предупреждения"
                : "Проблем нет";

            var size = 12f;
            var circle = new Rect(rect.x + (rect.width - size) / 2f, rect.y + (rect.height - size) / 2f + 4f, size, size);
            GUI.DrawTexture(circle, EditorGUIUtility.whiteTexture, ScaleMode.StretchToFill, true, 0f, color,
                Vector4.zero, new Vector4(size / 2f, size / 2f, size / 2f, size / 2f));
            GUI.Label(circle, new GUIContent(string.Empty, tooltip), GUIStyle.none);
        }

        private static string Summary(CheckReport report, CheckStatistics s)
        {
            if (report == null)
                return "Не запускалась в этой сессии";
            var ignored = s.Ignored > 0 ? $", подтверждено {s.Ignored}" : string.Empty;
            return $"{report.RunAt:dd.MM.yyyy HH:mm:ss} — найдено {s.Total}, ошибок {s.Errors}, " +
                   $"предупреждений {s.Warnings}{ignored}";
        }

        #endregion

        #region Settings page

        private void DrawSettingsPage()
        {
            var settings = DataTestsController.LoadSettings();
            if (_settingsTree == null || !ReferenceEquals(_settingsTree.WeakTargets[0], settings))
            {
                _settingsTree?.Dispose();
                _settingsTree = PropertyTree.Create(settings);
                // Что сейчас на диске, неизвестно: в памяти могла остаться несохранённая правка. Первая проверка
                // записывает настройки один раз
                _savedState = null;
            }

            EditorGUILayout.LabelField("Хранятся в ProjectSettings/DataTestsSettings.asset", EditorStyles.miniLabel);
            EditorGUILayout.Space();

            _settingsTree.Draw(false);
            _settingsTree.ApplyChanges();
            SaveIfChanged(settings);

            EditorGUILayout.Space();
            var ignored = settings.Ignored;
            var stale = 0;
            foreach (var entry in ignored)
                if (entry.Stale)
                    stale++;
            EditorGUILayout.LabelField(
                stale > 0
                    ? $"Подтверждённых отклонений: {ignored.Count} (возможно, устарело: {stale})"
                    : $"Подтверждённых отклонений: {ignored.Count}");

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Открыть список отклонений", GUILayout.Width(200)))
                    DataTestsWindow.OpenIgnored();
                GUILayout.FlexibleSpace();
            }
        }

        #endregion
    }
}
