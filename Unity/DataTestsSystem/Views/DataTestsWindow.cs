using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.Unity.DataTestsSystem.Views
{
    /// <summary>
    /// Окно проверок данных. Две вкладки:
    /// <list type="bullet">
    /// <item>«Отчёт» — выбор проверки, статистика, фильтр по категориям и поиску, список находок, экспорт
    /// видимого списка; у строки с проблемой кнопка «Игнорировать» (подтвердить отклонение);</item>
    /// <item>«Подтверждённые отклонения» — все отклонения по проверкам с кнопкой «Проверять» (убрать из списка);
    /// отклонение, не найденное при последней проверке, помечено иконкой «возможно, устарело».</item>
    /// </list>
    /// Клик по файлу — подсветить и выделить объект, двойной клик — открыть; клик по цели — подсветить цель;
    /// клик по владельцу — скопировать его ключ поиска (<see cref="FindingLocation.OwnerKey"/>), по полю — путь поля.
    /// У заголовка категории, которую проверка умеет исправлять (<see cref="IFixableCheck"/>), — кнопка «Исправить».
    /// Окно только отображает: запуск, исправление и отклонения передаются в <see cref="DataTestsController"/>.
    /// </summary>
    /// <remarks>
    /// По умолчанию скрыты категории с тяжестью <see cref="FindingSeverity.Ok"/> и подтверждённые отклонения.
    /// Текст, не помещающийся в столбец, обрезается многоточием: пути (файл, цель) — с начала, остальное — с конца.
    /// </remarks>
    internal sealed class DataTestsWindow : EditorWindow
    {
        private const int TabReport = 0;
        private const int TabIgnored = 1;

        private const float RowHeight = 20f;
        private const float CategoryColumnWidth = 130f;
        private const float ColumnGap = 12f;
        private const float ActionColumnWidth = 96f;
        private const float StaleColumnWidth = 22f;
        private const float GroupIndent = 16f;
        private const string Ellipsis = "…";
        private const int FitCacheLimit = 4096;

        private static readonly Color ErrorColor = new(0.95f, 0.35f, 0.35f);
        private static readonly Color WarningColor = new(0.95f, 0.75f, 0.25f);
        private static readonly Color OkColor = new(0.45f, 0.8f, 0.45f);
        private static readonly Color StripeColor = new(0f, 0f, 0f, 0.07f);
        private static readonly Color SelectedColor = new(0.24f, 0.48f, 0.9f, 0.3f);
        private static readonly Color SeparatorColor = new(0f, 0f, 0f, 0.35f);
        private static readonly Color IgnoredTint = new(1f, 1f, 1f, 0.55f);
        private static readonly Color GroupHeaderColor = new(0f, 0f, 0f, 0.14f);

        private static readonly Dictionary<string, string> FitCache = new();

        [SerializeField] private string checkId;
        [SerializeField] private string search = string.Empty;
        [SerializeField] private int tab;
        [SerializeField] private bool showIgnored;
        [SerializeField] private bool filtersExpanded;

        // Ключи «checkId/categoryId», у которых видимость переключена относительно значения по умолчанию.
        [SerializeField] private List<string> toggledCategories = new();

        // Ключи «checkId/categoryId», у которых раскрытие группы переключено относительно значения по умолчанию
        // (группы с проблемами раскрыты, «норма» свёрнута).
        [SerializeField] private List<string> toggledGroups = new();

        /// <summary>Строка списка отчёта: заголовок группы категории или находка.</summary>
        private readonly struct DisplayRow
        {
            public readonly FindingCategory Group;
            public readonly int GroupCount;
            public readonly CheckFinding Finding;

            public DisplayRow(FindingCategory group, int groupCount)
            {
                Group = group;
                GroupCount = groupCount;
                Finding = null;
            }

            public DisplayRow(CheckFinding finding)
            {
                Group = null;
                GroupCount = 0;
                Finding = finding;
            }
        }

        private Vector2 _scroll;
        private Vector2 _ignoredScroll;
        private CheckFinding _selected;
        private List<CheckFinding> _filtered;
        private List<DisplayRow> _rows;
        private CheckReport _rowsReport;
        private bool _rowsDirty = true;

        /// <summary>Открыть окно на вкладке отчёта; если указан Id — переключиться на эту проверку.</summary>
        public static void Open(string selectCheckId)
        {
            var window = GetWindow<DataTestsWindow>();
            window.titleContent = new GUIContent("Data Tests");
            window.tab = TabReport;
            if (!string.IsNullOrEmpty(selectCheckId))
                window.SelectCheck(selectCheckId);
            window.Show();
        }

        /// <summary>Открыть окно на вкладке подтверждённых отклонений.</summary>
        public static void OpenIgnored()
        {
            var window = GetWindow<DataTestsWindow>();
            window.titleContent = new GUIContent("Data Tests");
            window.tab = TabIgnored;
            window.Show();
        }

        private void OnEnable()
        {
            DataTestsController.OnReportChanged += HandleReportChanged;
            DataTestsController.OnIgnoredChanged += HandleIgnoredChanged;
        }

        private void OnDisable()
        {
            DataTestsController.OnReportChanged -= HandleReportChanged;
            DataTestsController.OnIgnoredChanged -= HandleIgnoredChanged;
        }

        private void HandleReportChanged(string changedCheckId)
        {
            if (string.IsNullOrEmpty(checkId))
                checkId = changedCheckId;
            if (changedCheckId == checkId)
                _rowsDirty = true;
            Repaint();
        }

        private void HandleIgnoredChanged()
        {
            _rowsDirty = true;
            Repaint();
        }

        private void SelectCheck(string id)
        {
            checkId = id;
            _rowsDirty = true;
            _scroll = Vector2.zero;
        }

        private void OnGUI()
        {
            DrawToolbar();
            DrawTabs();

            if (tab == TabIgnored)
            {
                DrawIgnoredTab();
                return;
            }

            var report = DataTestsController.GetReport(checkId);
            if (report == null)
            {
                EditorGUILayout.HelpBox("Проверка ещё не запускалась в этой сессии редактора. Нажмите «Запустить».",
                    MessageType.Info);
                return;
            }

            var statistics = DataTestsController.GetStatistics(report);
            DrawSummary(report, statistics);
            DrawCategoryFilters(report, statistics);
            EnsureRows(report);
            DrawColumnsHeader(ActionColumnWidth, GroupIndent, true, false);
            DrawRows(report);
        }

        #region Toolbar, tabs, summary

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            var checks = DataTestsController.GetChecks();
            if (checks.Count == 0)
            {
                GUILayout.Label("Проверок не найдено", EditorStyles.miniLabel);
            }
            else
            {
                var index = 0;
                var titles = new string[checks.Count];
                for (var i = 0; i < checks.Count; i++)
                {
                    titles[i] = checks[i].Title;
                    if (checks[i].Id == checkId)
                        index = i;
                }

                if (checks[index].Id != checkId)
                    SelectCheck(checks[index].Id);

                var newIndex = EditorGUILayout.Popup(index, titles, EditorStyles.toolbarPopup, GUILayout.Width(220));
                if (newIndex != index)
                    SelectCheck(checks[newIndex].Id);

                if (GUILayout.Button("Запустить", EditorStyles.toolbarButton, GUILayout.Width(80)))
                {
                    var check = checks[newIndex];
                    EditorApplication.delayCall += () => DataTestsController.Run(check);
                }
            }

            if (GUILayout.Button("Запустить все", EditorStyles.toolbarButton, GUILayout.Width(100)))
                EditorApplication.delayCall += DataTestsController.RunAll;

            var report = DataTestsController.GetReport(checkId);
            using (new EditorGUI.DisabledScope(report == null || tab != TabReport))
            {
                if (GUILayout.Button(new GUIContent("Экспорт", "Сохранить видимый список в текстовый файл"),
                        EditorStyles.toolbarButton, GUILayout.Width(70)))
                    Export(report);
            }

            GUILayout.FlexibleSpace();

            var newSearch = GUILayout.TextField(search, EditorStyles.toolbarSearchField, GUILayout.Width(260));
            if (newSearch != search)
            {
                search = newSearch;
                _rowsDirty = true;
            }

            if (GUILayout.Button("Настройки", EditorStyles.toolbarButton, GUILayout.Width(80)))
                DataTestsMenu.FindSettings();

            EditorGUILayout.EndHorizontal();
        }

        private void DrawTabs()
        {
            var ignoredCount = DataTestsController.GetIgnored().Count;
            var labels = new[] { "Отчёт", $"Подтверждённые отклонения ({ignoredCount})" };
            EditorGUILayout.Space(2f);
            var newTab = GUILayout.Toolbar(tab, labels);
            if (newTab != tab)
                tab = newTab;
            EditorGUILayout.Space(2f);
        }

        private static void DrawSummary(CheckReport report, CheckStatistics s)
        {
            EditorGUILayout.LabelField($"{report.Title} — {report.RunAt:dd.MM.yyyy HH:mm:ss}", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                $"Найдено: {s.Total}     Норма: {s.Ok}     Предупреждения: {s.Warnings}     Ошибки: {s.Errors}" +
                $"     Подтверждено: {s.Ignored}     Файлов: {report.ScannedFiles} (пропущено: {report.SkippedFiles})");
        }

        /// <summary>Фильтры категорий — столбиком в сворачиваемой группе.</summary>
        private void DrawCategoryFilters(CheckReport report, CheckStatistics statistics)
        {
            filtersExpanded = EditorGUILayout.Foldout(filtersExpanded, "Фильтр категорий", true, GroupHeaderStyle);
            if (!filtersExpanded)
                return;

            using (new EditorGUI.IndentLevelScope())
            {
                foreach (var category in report.Categories)
                {
                    var label = $"{category.Title} ({statistics.ByCategory[category.Id]})";
                    var visible = IsVisible(report.CheckId, category);

                    var prevColor = GUI.contentColor;
                    GUI.contentColor = SeverityColor(category.Severity);
                    var newVisible = EditorGUILayout.ToggleLeft(label, visible);
                    GUI.contentColor = prevColor;

                    if (newVisible != visible)
                        ToggleVisibility(report.CheckId, category);
                }

                var newShowIgnored = EditorGUILayout.ToggleLeft($"Подтверждённые ({statistics.Ignored})", showIgnored);
                if (newShowIgnored != showIgnored)
                {
                    showIgnored = newShowIgnored;
                    _rowsDirty = true;
                }
            }

            EditorGUILayout.Space(2f);
        }

        #endregion

        #region Report rows

        /// <summary>
        /// Отбор находок по фильтрам (<see cref="_filtered"/> — для экспорта) и строки списка: группы категорий
        /// по тяжести (ошибки → предупреждения → норма), внутри — по файлу и полю; свёрнутая группа — только
        /// заголовок.
        /// </summary>
        private void EnsureRows(CheckReport report)
        {
            if (!_rowsDirty && ReferenceEquals(_rowsReport, report) && _rows != null)
                return;

            var byCategory = new Dictionary<string, List<CheckFinding>>();
            _filtered = new List<CheckFinding>();
            foreach (var finding in report.Findings)
            {
                if (!IsVisible(report.CheckId, report.GetCategory(finding.CategoryId)))
                    continue;
                if (!showIgnored && DataTestsController.IsIgnored(report.CheckId, finding))
                    continue;
                if (!MatchesSearch(finding))
                    continue;

                if (!byCategory.TryGetValue(finding.CategoryId, out var list))
                    byCategory[finding.CategoryId] = list = new List<CheckFinding>();
                list.Add(finding);
            }

            var categories = new List<FindingCategory>(report.Categories);
            categories.Sort((a, b) => b.Severity.CompareTo(a.Severity));

            _rows = new List<DisplayRow>();
            foreach (var category in categories)
            {
                if (!byCategory.TryGetValue(category.Id, out var list))
                    continue;

                list.Sort((a, b) =>
                {
                    var byPath = string.Compare(a.Location.AssetPath, b.Location.AssetPath, StringComparison.Ordinal);
                    return byPath != 0
                        ? byPath
                        : string.Compare(a.Location.PropertyPath, b.Location.PropertyPath, StringComparison.Ordinal);
                });
                _filtered.AddRange(list);

                _rows.Add(new DisplayRow(category, list.Count));
                if (IsExpanded(report.CheckId, category))
                    foreach (var finding in list)
                        _rows.Add(new DisplayRow(finding));
            }

            _rowsReport = report;
            _rowsDirty = false;
        }

        private bool IsExpanded(string reportCheckId, FindingCategory category)
        {
            var byDefault = category.Severity != FindingSeverity.Ok;
            return toggledGroups.Contains(VisibilityKey(reportCheckId, category)) ? !byDefault : byDefault;
        }

        private void ToggleExpanded(string reportCheckId, FindingCategory category)
        {
            var key = VisibilityKey(reportCheckId, category);
            if (!toggledGroups.Remove(key))
                toggledGroups.Add(key);
            _rowsDirty = true;
        }

        private bool MatchesSearch(CheckFinding finding)
        {
            if (string.IsNullOrEmpty(search))
                return true;

            return Contains(finding.Location.AssetPath) || Contains(finding.Location.OwnerLabel) ||
                   Contains(finding.Location.PropertyPath) || Contains(finding.Target) ||
                   Contains(finding.TargetAssetPath) || Contains(finding.Details);

            bool Contains(string value) => value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void DrawRows(CheckReport report)
        {
            if (_rows.Count == 0)
            {
                EditorGUILayout.HelpBox("Нет находок по выбранным фильтрам.", MessageType.None);
                return;
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            var area = GUILayoutUtility.GetRect(0f, _rows.Count * RowHeight, GUILayout.ExpandWidth(true));

            var first = Mathf.Max(0, (int)(_scroll.y / RowHeight));
            var last = Mathf.Min(_rows.Count, first + (int)(position.height / RowHeight) + 2);
            for (var i = first; i < last; i++)
            {
                var row = new Rect(area.x, area.y + i * RowHeight, area.width, RowHeight);
                var item = _rows[i];
                if (item.Group != null)
                {
                    DrawGroupHeader(row, report, item.Group, item.GroupCount);
                    continue;
                }

                if (ReferenceEquals(item.Finding, _selected))
                    EditorGUI.DrawRect(row, SelectedColor);
                else if (i % 2 == 1)
                    EditorGUI.DrawRect(row, StripeColor);
                DrawReportRow(row, report, item.Finding);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawGroupHeader(Rect row, CheckReport report, FindingCategory category, int count)
        {
            EditorGUI.DrawRect(row, GroupHeaderColor);
            var expanded = IsExpanded(report.CheckId, category);

            var foldoutWidth = row.width - 4f;
            if (DataTestsController.CanFix(report.CheckId, category.Id))
            {
                foldoutWidth -= ActionColumnWidth;
                var fixRect = new Rect(row.xMax - ActionColumnWidth, row.y + 1f, ActionColumnWidth - 4f,
                    row.height - 2f);
                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                {
                    if (GUI.Button(fixRect, new GUIContent("Исправить",
                            "Исправить все находки категории, кроме подтверждённых отклонений"), EditorStyles.miniButton))
                        ConfirmFix(report, category);
                }
            }

            var prevColor = GUI.contentColor;
            GUI.contentColor = SeverityColor(category.Severity);
            var newExpanded = EditorGUI.Foldout(new Rect(row.x + 4f, row.y, foldoutWidth, row.height), expanded,
                $"{category.Title} ({count})", true, GroupHeaderStyle);
            GUI.contentColor = prevColor;

            if (newExpanded != expanded)
            {
                ToggleExpanded(report.CheckId, category);
                Repaint();
            }
        }

        private static void ConfirmFix(CheckReport report, FindingCategory category)
        {
            var check = (IFixableCheck)DataTestsController.GetCheck(report.CheckId);
            var count = DataTestsController.CountFixable(report.CheckId, category.Id);
            var message = $"{check.DescribeFix(category.Id)}\n\nНаходок к исправлению: {count}. " +
                          "Подтверждённые отклонения не трогаются. После исправления проверка перезапустится.";
            if (!EditorUtility.DisplayDialog($"Исправить «{category.Title}»", message, "Исправить", "Отмена"))
                return;

            var checkId = report.CheckId;
            var categoryId = category.Id;
            EditorApplication.delayCall += () => DataTestsController.Fix(checkId, categoryId);
        }

        private static GUIStyle _groupHeaderStyle;

        private static GUIStyle GroupHeaderStyle =>
            _groupHeaderStyle ??= new GUIStyle(EditorStyles.foldout) { fontStyle = FontStyle.Bold };

        private void DrawReportRow(Rect row, CheckReport report, CheckFinding finding)
        {
            var category = report.GetCategory(finding.CategoryId);
            var ignored = DataTestsController.IsIgnored(report.CheckId, finding);

            var actionRect = new Rect(row.xMax - ActionColumnWidth, row.y + 1f, ActionColumnWidth - 4f, row.height - 2f);
            var cells = new Rect(row.x + GroupIndent, row.y, row.width - ActionColumnWidth - GroupIndent, row.height);

            if (ignored)
            {
                if (GUI.Button(actionRect, new GUIContent("Проверять", "Убрать из подтверждённых отклонений"),
                        EditorStyles.miniButton))
                    DataTestsController.Unignore(report.CheckId, finding.Key);
            }
            else if (category.Severity != FindingSeverity.Ok)
            {
                if (GUI.Button(actionRect, new GUIContent("Игнорировать", "Подтвердить отклонение"),
                        EditorStyles.miniButton))
                    DataTestsController.Ignore(report.CheckId, finding);
            }

            var prevColor = GUI.color;
            if (ignored)
                GUI.color = IgnoredTint;
            // Категория — заголовок группы, отдельного столбца в отчёте нет.
            DrawFindingCells(cells, null, SeverityColor(category.Severity), finding.Location,
                string.IsNullOrEmpty(finding.TargetAssetPath) ? finding.Target : finding.TargetAssetPath,
                string.IsNullOrEmpty(finding.Details) ? finding.Target : $"{finding.Target}\n{finding.Details}",
                finding.TargetAssetPath, finding.Details, finding);
            GUI.color = prevColor;
        }

        #endregion

        #region Ignored tab

        private void DrawIgnoredTab()
        {
            var entries = DataTestsController.GetIgnored();
            if (entries.Count == 0)
            {
                EditorGUILayout.HelpBox("Подтверждённых отклонений нет. Они добавляются кнопкой «Игнорировать» " +
                                        "у строки отчёта.", MessageType.Info);
                return;
            }

            // Группы по проверкам в порядке списка проверок; отклонения неизвестных проверок — в конце.
            var groups = new List<(string id, string title, List<IgnoredFinding> items)>();
            foreach (var check in DataTestsController.GetChecks())
                groups.Add((check.Id, check.Title, new List<IgnoredFinding>()));
            foreach (var entry in entries)
            {
                var index = groups.FindIndex(g => g.id == entry.CheckId);
                if (index < 0)
                {
                    groups.Add((entry.CheckId, $"{entry.CheckId} (проверка не найдена)", new List<IgnoredFinding>()));
                    index = groups.Count - 1;
                }

                if (MatchesSearch(entry))
                    groups[index].items.Add(entry);
            }

            _ignoredScroll = EditorGUILayout.BeginScrollView(_ignoredScroll);
            foreach (var (id, title, items) in groups)
            {
                if (items.Count == 0)
                    continue;

                var stale = items.FindAll(e => e.Stale).Count;
                EditorGUILayout.Space(4f);
                EditorGUILayout.LabelField(
                    stale > 0 ? $"{title} — {items.Count} (возможно, устарело: {stale})" : $"{title} — {items.Count}",
                    EditorStyles.boldLabel);
                DrawColumnsHeader(ActionColumnWidth, StaleColumnWidth, false, true);

                for (var i = 0; i < items.Count; i++)
                {
                    var row = GUILayoutUtility.GetRect(0f, RowHeight, GUILayout.ExpandWidth(true));
                    if (i % 2 == 1)
                        EditorGUI.DrawRect(row, StripeColor);
                    DrawIgnoredRow(row, id, items[i]);
                }
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawIgnoredRow(Rect row, string entryCheckId, IgnoredFinding entry)
        {
            var actionRect = new Rect(row.xMax - ActionColumnWidth, row.y + 1f, ActionColumnWidth - 4f, row.height - 2f);
            var staleRect = new Rect(row.x, row.y, StaleColumnWidth, row.height);
            var cells = new Rect(row.x + StaleColumnWidth, row.y, row.width - ActionColumnWidth - StaleColumnWidth,
                row.height);

            if (GUI.Button(actionRect, new GUIContent("Проверять", "Убрать из подтверждённых отклонений"),
                    EditorStyles.miniButton))
                DataTestsController.Unignore(entryCheckId, entry.Key);

            if (entry.Stale)
            {
                var icon = EditorGUIUtility.IconContent("console.warnicon.sml");
                GUI.Label(staleRect, new GUIContent(icon.image,
                    $"Возможно, устарело: при проверке {entry.StaleSince} эта находка не встретилась. " +
                    "Проблема исправлена или место сдвинулось — проверьте и уберите отклонение кнопкой «Проверять»."));
            }

            var location = new FindingLocation(entry.AssetPath, 0, entry.OwnerLabel, entry.PropertyPath, entry.OwnerKey);
            DrawFindingCells(cells, entry.CategoryTitle, GUI.contentColor, location, entry.Target,
                $"{entry.Target}\nПодтверждено: {entry.AddedAt}", entry.Target, null, null);
        }

        private bool MatchesSearch(IgnoredFinding entry)
        {
            if (string.IsNullOrEmpty(search))
                return true;
            return Contains(entry.AssetPath) || Contains(entry.OwnerLabel) || Contains(entry.PropertyPath) ||
                   Contains(entry.Target) || Contains(entry.CategoryTitle);

            bool Contains(string value) =>
                value != null && value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        #endregion

        #region Cells

        /// <param name="categoryWidth">Ширина столбца категории; 0 — столбца нет.</param>
        private static void ColumnRects(Rect row, float categoryWidth, out Rect category, out Rect file,
            out Rect owner, out Rect property, out Rect target)
        {
            var rest = row.width - categoryWidth;
            var x = row.x;
            category = new Rect(x, row.y, categoryWidth, row.height);
            x += categoryWidth;
            file = new Rect(x, row.y, rest * 0.34f, row.height);
            x += file.width;
            owner = new Rect(x, row.y, rest * 0.2f, row.height);
            x += owner.width;
            property = new Rect(x, row.y, rest * 0.18f, row.height);
            x += property.width;
            target = new Rect(x, row.y, row.xMax - x, row.height);

            // Зазор справа от каждого столбца: текст соседних колонок не слипается.
            if (categoryWidth > 0f)
                category.width -= ColumnGap;
            file.width -= ColumnGap;
            owner.width -= ColumnGap;
            property.width -= ColumnGap;
            target.width -= ColumnGap;
        }

        /// <param name="rightReserve">Ширина справа под кнопку действия.</param>
        /// <param name="leftReserve">Ширина слева под иконку.</param>
        /// <param name="aboveScroll">Шапка над прокруткой: строки уже на ширину полосы прокрутки.</param>
        /// <param name="withCategory">Есть столбец категории.</param>
        private static void DrawColumnsHeader(float rightReserve, float leftReserve, bool aboveScroll,
            bool withCategory)
        {
            DrawSeparator();
            var row = GUILayoutUtility.GetRect(0f, RowHeight, GUILayout.ExpandWidth(true));
            row.xMax -= (aboveScroll ? GUI.skin.verticalScrollbar.fixedWidth : 0f) + rightReserve;
            row.xMin += leftReserve;
            ColumnRects(row, withCategory ? CategoryColumnWidth : 0f, out var category, out var file, out var owner,
                out var property, out var target);
            if (withCategory)
                GUI.Label(category, "Категория", EditorStyles.boldLabel);
            GUI.Label(file, "Файл", EditorStyles.boldLabel);
            GUI.Label(owner, "Владелец", EditorStyles.boldLabel);
            GUI.Label(property, "Поле", EditorStyles.boldLabel);
            GUI.Label(target, "Цель", EditorStyles.boldLabel);
            DrawSeparator();
        }

        private static void DrawSeparator()
        {
            var line = GUILayoutUtility.GetRect(0f, 1f, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(line, SeparatorColor);
        }

        /// <summary>
        /// Ячейки строки и клики по ним. <paramref name="categoryTitle"/> null — без столбца категории (строка
        /// группы отчёта). <paramref name="selectable"/> — находка отчёта для выделения строки; null — строка
        /// вкладки отклонений.
        /// </summary>
        private void DrawFindingCells(Rect cells, string categoryTitle, Color categoryColor, FindingLocation location,
            string targetText, string targetTooltip, string targetAssetPath, string categoryTooltip,
            CheckFinding selectable)
        {
            ColumnRects(cells, categoryTitle != null ? CategoryColumnWidth : 0f, out var categoryRect,
                out var fileRect, out var ownerRect, out var propertyRect, out var targetRect);

            var e = Event.current;
            if (e.type == EventType.MouseDown && cells.Contains(e.mousePosition))
            {
                if (selectable != null)
                    _selected = selectable;

                if (fileRect.Contains(e.mousePosition))
                {
                    if (e.clickCount == 2)
                        FindingNavigation.Open(location);
                    else
                        FindingNavigation.Ping(location);
                }
                else if (targetRect.Contains(e.mousePosition))
                    FindingNavigation.PingPath(targetAssetPath);
                else if (ownerRect.Contains(e.mousePosition))
                    Copy(location.OwnerKey);
                else if (propertyRect.Contains(e.mousePosition))
                    Copy(location.PropertyPath);

                e.Use();
                Repaint();
            }

            var style = EditorStyles.label;
            if (categoryTitle != null)
            {
                var prevColor = GUI.contentColor;
                GUI.contentColor = categoryColor;
                GUI.Label(categoryRect, new GUIContent(Fit(categoryTitle, categoryRect.width, style, false),
                    categoryTooltip), style);
                GUI.contentColor = prevColor;
            }

            GUI.Label(fileRect, new GUIContent(Fit(location.AssetPath, fileRect.width, style, true),
                location.AssetPath), style);
            GUI.Label(ownerRect, new GUIContent(Fit(location.OwnerLabel, ownerRect.width, style, false),
                location.OwnerLabel), style);
            GUI.Label(propertyRect, new GUIContent(Fit(location.PropertyPath, propertyRect.width, style, false),
                location.PropertyPath), style);
            GUI.Label(targetRect, new GUIContent(Fit(targetText, targetRect.width, style, true), targetTooltip), style);
        }

        private void Copy(string text)
        {
            if (string.IsNullOrEmpty(text))
                return;
            EditorGUIUtility.systemCopyBuffer = text;
            ShowNotification(new GUIContent($"Скопировано: {text}"), 1.5);
        }

        /// <summary>
        /// Текст, умещающийся в ширину столбца; лишнее заменяется многоточием в начале
        /// (<paramref name="cutStart"/> — для путей, важен хвост) или в конце.
        /// </summary>
        private static string Fit(string text, float width, GUIStyle style, bool cutStart)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            // Перевод строки в ячейке не показывается: одна строка, переносы — пробелами.
            text = text.Replace('\n', ' ').Replace('\r', ' ');

            var key = $"{(cutStart ? 's' : 'e')}{(int)width}|{text}";
            if (FitCache.TryGetValue(key, out var cached))
                return cached;
            if (FitCache.Count >= FitCacheLimit)
                FitCache.Clear();

            var result = text;
            if (style.CalcSize(new GUIContent(text)).x > width)
            {
                // Наибольшая длина сохранённой части, при которой строка с многоточием помещается.
                int low = 0, high = text.Length - 1;
                while (low < high)
                {
                    var mid = (low + high + 1) / 2;
                    if (style.CalcSize(new GUIContent(Cut(text, mid, cutStart))).x <= width)
                        low = mid;
                    else
                        high = mid - 1;
                }

                result = Cut(text, low, cutStart);
            }

            FitCache[key] = result;
            return result;
        }

        private static string Cut(string text, int keep, bool cutStart) =>
            cutStart ? Ellipsis + text.Substring(text.Length - keep) : text.Substring(0, keep) + Ellipsis;

        #endregion

        #region Export & visibility

        private void Export(CheckReport report)
        {
            EnsureRows(report);
            var fileName = $"DataTests_{report.CheckId}_{report.RunAt:yyyyMMdd_HHmmss}.txt";
            var path = EditorUtility.SaveFilePanel("Экспорт отчёта", string.Empty, fileName, "txt");
            if (string.IsNullOrEmpty(path))
                return;

            ReportTextExporter.Write(path, report, DataTestsController.GetStatistics(report), _filtered,
                DescribeFilter(report), f => DataTestsController.IsIgnored(report.CheckId, f));
            EditorUtility.RevealInFinder(path);
        }

        private string DescribeFilter(CheckReport report)
        {
            var visible = new List<string>();
            foreach (var category in report.Categories)
                if (IsVisible(report.CheckId, category))
                    visible.Add(category.Title);

            var categories = visible.Count == report.Categories.Count ? "все" : string.Join(", ", visible);
            var ignored = showIgnored ? "показаны" : "скрыты";
            return string.IsNullOrEmpty(search)
                ? $"категории: {categories}; подтверждённые отклонения: {ignored}"
                : $"категории: {categories}; подтверждённые отклонения: {ignored}; поиск: «{search}»";
        }

        private bool IsVisible(string reportCheckId, FindingCategory category)
        {
            var byDefault = category.Severity != FindingSeverity.Ok;
            return toggledCategories.Contains(VisibilityKey(reportCheckId, category)) ? !byDefault : byDefault;
        }

        private void ToggleVisibility(string reportCheckId, FindingCategory category)
        {
            var key = VisibilityKey(reportCheckId, category);
            if (!toggledCategories.Remove(key))
                toggledCategories.Add(key);
            _rowsDirty = true;
        }

        private static string VisibilityKey(string reportCheckId, FindingCategory category) =>
            $"{reportCheckId}/{category.Id}";

        private static Color SeverityColor(FindingSeverity severity) => severity switch
        {
            FindingSeverity.Error => ErrorColor,
            FindingSeverity.Warning => WarningColor,
            _ => OkColor
        };

        #endregion
    }
}
