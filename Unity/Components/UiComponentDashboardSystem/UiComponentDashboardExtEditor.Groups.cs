#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.Components.Misc.Controls;
using Vortex.Unity.Components.UiComponentDashboardSystem.Editor;
using Vortex.Unity.UI.UIComponents;
using Object = UnityEngine.Object;

namespace Vortex.Unity.Components.UiComponentDashboardSystem
{
    /// <summary>
    /// Группы панели: построение по индексу, сортировка, отрисовка и кэш сериализованных представлений
    /// управляющих скриптов (ТЗ 2.3–2.5, 4).
    /// </summary>
    public partial class UiComponentDashboard
    {
        /// <summary>Высота строки заголовка коробки группы и записи.</summary>
        private const float HeaderHeight = 22f;

        /// <summary>Отступ слева у тела группы.</summary>
        private const float BodyIndent = 12f;

        private static GUIStyle _headerLabelStyle;

        /// <summary>Мелкий текст заголовка, выровненный по центру строки по вертикали.</summary>
        private static GUIStyle HeaderLabelStyle =>
            _headerLabelStyle ??= new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleLeft };

        private static GUIStyle _headerErrorStyle;

        /// <summary>Мелкий текст ошибки в заголовке — красный, по центру строки по вертикали.</summary>
        private static GUIStyle HeaderErrorStyle =>
            _headerErrorStyle ??= new GUIStyle(HeaderLabelStyle)
            {
                normal = { textColor = new Color(1f, 0.35f, 0.35f) }, fontStyle = FontStyle.Bold
            };

        /// <summary>
        /// Компоненты индекса, на GameObject которых больше одного <see cref="UIComponent"/>, — ошибка вёрстки,
        /// подсвечивается в группе. Собирается вместе с группами.
        /// </summary>
        [NonSerialized] private readonly HashSet<UIComponent> _sharedObjectComponents = new();

        /// <summary>Свёрнутые записи скриптов; по умолчанию записи развёрнуты.</summary>
        [NonSerialized] private readonly HashSet<Object> _collapsedEntries = new();

        /// <summary>
        /// Поле позиции части у управляющих скриптов, которые её имеют: имена берутся из констант самих скриптов.
        /// Скрипта нет в списке — совпадения позиций для него не ищутся (позиции у него нет).
        /// </summary>
        private static readonly Dictionary<Type, string> PositionFields = new()
        {
            { typeof(SetTextComponent), SetTextComponent.PositionField },
            { typeof(SetSpriteComponent), SetSpriteComponent.PositionField },
            { typeof(SetActionComponent), SetActionComponent.PositionField }
        };

        /// <summary>Группы нужно перестроить при следующей отрисовке.</summary>
        [NonSerialized] private bool _groupsDirty = true;

        /// <summary>Режим сортировки, по которому собраны группы: его смена тоже требует пересборки.</summary>
        [NonSerialized] private DashboardSortMode _builtSortMode;

        /// <summary>Удалённых элементов индекса при последней сборке (до следующего Scan).</summary>
        [NonSerialized] private int _deletedCount;

        /// <summary>Индекс был пуст при последней сборке.</summary>
        [NonSerialized] private bool _builtIndexEmpty;

        /// <summary>
        /// Динамических групп (без управляющих скриптов) без ошибки вёрстки при последней сборке — столько скрывает
        /// флаг «Скрыть динамические».
        /// </summary>
        [NonSerialized] private int _dynamicCount;

        /// <summary>Подпись флага скрытия динамических групп: при включённом — сколько групп скрыто.</summary>
        private string HideDynamicLabel =>
            hideDynamic ? $"Скрыть динамические (скрыто: {_dynamicCount})" : "Скрыть динамические";

        /// <summary>Группы в порядке вывода.</summary>
        [NonSerialized] private readonly List<DashboardGroup> _groups = new();

        /// <summary>Развёрнутые группы; по умолчанию все свёрнуты.</summary>
        [NonSerialized] private readonly HashSet<UIComponent> _expanded = new();

        /// <summary>
        /// Сериализованные представления управляющих скриптов: создаются при сборке групп, живут, пока скрипт
        /// в группах, не пересоздаются при пересборке и освобождаются при закрытии инспектора.
        /// </summary>
        [NonSerialized] private readonly Dictionary<Object, SerializedObject> _serialized = new();

        [OnInspectorGUI, PropertyOrder(4), ShowIf(nameof(IsSingleSelection))]
        private void DrawGroups()
        {
            // Пересборка — только на Layout: правка индекса в событии клика (Scan) не меняет число контролов
            // посреди прохода; всё ниже рисуется по состоянию последней сборки.
            if ((_groupsDirty || _builtSortMode != sortMode) && Event.current.type == EventType.Layout)
                RebuildGroups();

            if (_builtIndexEmpty)
            {
                EditorGUILayout.HelpBox("Индекс пуст — нажмите Scan.", MessageType.Info);
                return;
            }

            if (_deletedCount > 0)
                EditorGUILayout.HelpBox($"В индексе удалённых компонентов: {_deletedCount} — их группы не строятся, " +
                                        "нажмите Scan.", MessageType.Warning);

            // Списки локализации — свежие на каждый проход, общие для всех событий прохода.
            if (Event.current.type == EventType.Layout)
                LocalizationListsCache.Reset();
            foreach (var group in _groups)
                if (!hideDynamic || !IsHideableDynamic(group))
                    DrawGroup(group);
        }

        /// <summary>
        /// Группа скрывается флагом «Скрыть динамические»: динамическая и без ошибки вёрстки — группы с ошибкой
        /// («несколько UIComponent») показываются всегда.
        /// </summary>
        private bool IsHideableDynamic(DashboardGroup group) =>
            group.IsDynamic && !_sharedObjectComponents.Contains(group.Component);

        #region Построение

        /// <summary>
        /// Собрать группы по индексу; удалённые элементы (до следующего Scan) пропускаются и считаются. Флаг
        /// пересборки снимается только после успешной сборки: исключение повторится на следующем событии.
        /// </summary>
        private void RebuildGroups()
        {
            _groups.Clear();
            _deletedCount = 0;
            _builtIndexEmpty = index.Length == 0;
            _sharedObjectComponents.Clear();

            var nameCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var component in index)
            {
                if (component == null)
                {
                    _deletedCount++;
                    continue;
                }

                var name = component.gameObject.name;
                nameCounts[name] = nameCounts.TryGetValue(name, out var count) ? count + 1 : 1;
            }

            foreach (var component in index)
            {
                if (component == null)
                    continue;

                var path = nameCounts[component.gameObject.name] > 1 ? PathFromRoot(component.transform) : "";
                _groups.Add(BuildGroup(component, path));
                if (component.GetComponents<UIComponent>().Length > 1)
                    _sharedObjectComponents.Add(component);
            }

            SortGroups();
            _dynamicCount = _groups.Count(IsHideableDynamic);
            PruneSerialized();
            _builtSortMode = sortMode;
            _groupsDirty = false;
        }

        private DashboardGroup BuildGroup(UIComponent component, string path)
        {
            var entries = new List<DashboardControlEntry>();
            var ordinals = new Dictionary<Type, int>();
            var positions = new Dictionary<(Type Type, int Position), int>();

            foreach (var behaviour in component.GetComponents<MonoBehaviour>())
            {
                if (behaviour is not IUIComponentControl control)
                    continue;

                var type = behaviour.GetType();
                var ordinal = ordinals[type] = ordinals.TryGetValue(type, out var last) ? last + 1 : 1;
                entries.Add(new DashboardControlEntry(behaviour, GetState(control, component, type), ordinal));

                // Совпадение позиций — только среди скриптов с позицией, пишущих в части этой группы.
                if (control.Target != component || !PositionFields.TryGetValue(type, out var positionField))
                    continue;

                var serialized = GetSerialized(behaviour);
                serialized.Update();
                var position = serialized.FindProperty(positionField);

                var key = (type, position.intValue);
                positions[key] = positions.TryGetValue(key, out var count) ? count + 1 : 1;
            }

            var conflicts = positions.Where(pair => pair.Value > 1)
                .Select(pair => new DashboardPositionConflict(pair.Key.Type, pair.Key.Position));
            return new DashboardGroup(component, entries, conflicts, path);
        }

        /// <summary>Ошибка ссылки важнее отсутствия вида.</summary>
        private static ControlEntryState GetState(IUIComponentControl control, UIComponent component, Type type)
        {
            if (control.Target == null)
                return ControlEntryState.NoTarget;
            if (control.Target != component)
                return ControlEntryState.ForeignTarget;
            return ControlViewRegistry.TryGet(type, out _) ? ControlEntryState.Ok : ControlEntryState.NoView;
        }

        /// <summary>Путь от корня дашборда до родителя слоя: «Корень/…/Родитель»; у самого корня — пусто.</summary>
        private string PathFromRoot(Transform target)
        {
            if (target == transform)
                return "";

            var names = new List<string>();
            for (var current = target.parent; current != null; current = current.parent)
            {
                names.Add(current.name);
                if (current == transform)
                    break;
            }

            names.Reverse();
            return string.Join("/", names);
        }

        private void SortGroups()
        {
            List<DashboardGroup> sorted;
            if (sortMode == DashboardSortMode.Alphabetical)
                sorted = _groups.OrderBy(group => group.Component.gameObject.name, StringComparer.Ordinal).ToList();
            else
            {
                RefreshTraversal();
                var order = new Dictionary<UIComponent, int>();
                for (var i = 0; i < _traversal.Count; i++)
                    order[_traversal[i]] = i;
                sorted = _groups.OrderBy(group => order.TryGetValue(group.Component, out var i) ? i : int.MaxValue)
                    .ToList();
            }

            _groups.Clear();
            _groups.AddRange(sorted);
        }

        /// <summary>Убрать сериализованные представления скриптов, которых больше нет в группах.</summary>
        private void PruneSerialized()
        {
            var alive = new HashSet<Object>();
            foreach (var group in _groups)
            foreach (var entry in group.Entries)
                alive.Add(entry.Control);

            var aliveComponents = new HashSet<UIComponent>(_groups.Select(group => group.Component));
            _expanded.RemoveWhere(component => !aliveComponents.Contains(component));
            _collapsedEntries.RemoveWhere(key => !alive.Contains(key));
            foreach (var key in _serialized.Keys.Where(key => !alive.Contains(key)).ToList())
            {
                _serialized[key].Dispose();
                _serialized.Remove(key);
            }
        }

        /// <summary>Освободить все сериализованные представления (закрытие инспектора).</summary>
        private void DisposeSerialized()
        {
            foreach (var serialized in _serialized.Values)
                serialized.Dispose();
            _serialized.Clear();
        }

        private SerializedObject GetSerialized(Object target)
        {
            if (!_serialized.TryGetValue(target, out var serialized))
                _serialized[target] = serialized = new SerializedObject(target);
            return serialized;
        }

        #endregion

        #region Отрисовка

        private void DrawGroup(DashboardGroup group)
        {
            var component = group.Component;
            var expanded = _expanded.Contains(component);

            // Раскладка в стиле Odin FoldoutGroup — образец PropertyFoldoutGroupAttribute.cs:132-154.
            SirenixEditorGUI.BeginBox();
            SirenixEditorGUI.BeginBoxHeader();
            expanded = DrawHeaderFoldout(expanded, component.gameObject.name);
            if (group.Path.Length > 0)
                DrawHeaderLabel(group.Path);
            GUILayout.FlexibleSpace();
            if (group.IsDynamic)
                DrawHeaderLabel("динамическая");
            if (!IsActiveUnderRoot(component.transform))
                DrawHeaderLabel("неактивен");
            var sharedObject = _sharedObjectComponents.Contains(component);
            if (sharedObject)
                GUILayout.Label("несколько UIComponent", HeaderErrorStyle, GUILayout.Height(HeaderHeight));
            DrawHeaderPing(component);
            SirenixEditorGUI.EndBoxHeader();

            if (expanded)
                _expanded.Add(component);
            else
                _expanded.Remove(component);

            if (SirenixEditorGUI.BeginFadeGroup(component, expanded))
            {
                // Отступ тела группы — визуальная сепарация записей от заголовка группы.
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(BodyIndent);
                EditorGUILayout.BeginVertical();
                if (sharedObject)
                    EditorGUILayout.HelpBox("На объекте несколько UIComponent — ошибка вёрстки: управляющие скрипты " +
                                            "объекта попадают в группу каждого из них. Оставьте один UIComponent.",
                        MessageType.Error);
                foreach (var entry in group.Entries)
                    DrawEntry(entry, HasSameType(group, entry));
                foreach (var conflict in group.Conflicts)
                    EditorGUILayout.HelpBox(
                        $"{conflict.ControlType.Name}: несколько скриптов пишут в позицию {conflict.Position} — " +
                        "побеждает последний.", MessageType.Warning);
                EditorGUILayout.EndVertical();
                EditorGUILayout.EndHorizontal();
            }

            SirenixEditorGUI.EndFadeGroup();
            SirenixEditorGUI.EndBox();
        }

        /// <summary>
        /// Слой активен в пределах дашборда: <c>activeSelf</c> у него и у всех предков до корня дашборда. Не
        /// <c>activeInHierarchy</c> — у префаба-ассета в окне Project он ложен у всех объектов.
        /// </summary>
        private bool IsActiveUnderRoot(Transform target)
        {
            for (var current = target; current != null; current = current.parent)
            {
                if (!current.gameObject.activeSelf)
                    return false;
                if (current == transform)
                    break;
            }

            return true;
        }

        /// <summary>В группе есть другой скрипт того же типа — номер нужен, чтобы их различать.</summary>
        private static bool HasSameType(DashboardGroup group, DashboardControlEntry entry)
        {
            var type = entry.Control.GetType();
            foreach (var other in group.Entries)
                if (other != entry && other.Control.GetType() == type)
                    return true;
            return false;
        }

        /// <summary>
        /// Запись скрипта — своя складывающаяся коробка в стиле Odin FoldoutGroup; по умолчанию развёрнута.
        /// </summary>
        /// <param name="entry">Запись скрипта.</param>
        /// <param name="numbered">Показывать номер среди скриптов того же типа.</param>
        private void DrawEntry(DashboardControlEntry entry, bool numbered)
        {
            var control = entry.Control;
            var title = numbered ? $"{control.GetType().Name} #{entry.Ordinal}" : control.GetType().Name;
            var expanded = !_collapsedEntries.Contains(control);

            SirenixEditorGUI.BeginBox();
            SirenixEditorGUI.BeginBoxHeader();
            expanded = DrawHeaderFoldout(expanded, title);
            GUILayout.FlexibleSpace();
            DrawHeaderPing(control);
            SirenixEditorGUI.EndBoxHeader();

            if (expanded)
                _collapsedEntries.Remove(control);
            else
                _collapsedEntries.Add(control);

            if (SirenixEditorGUI.BeginFadeGroup(control, expanded))
            {
                switch (entry.State)
                {
                    case ControlEntryState.Ok:
                        ControlViewRegistry.TryGet(control.GetType(), out var view);
                        var serialized = GetSerialized(control);
                        serialized.Update();
                        view.Draw(serialized);
                        serialized.ApplyModifiedProperties();
                        break;
                    case ControlEntryState.NoTarget:
                        EditorGUILayout.HelpBox("Ссылка на UIComponent пуста.", MessageType.Error);
                        break;
                    case ControlEntryState.ForeignTarget:
                        EditorGUILayout.HelpBox("Ссылка указывает на чужой UIComponent " +
                                                $"«{((IUIComponentControl)control).Target.name}».", MessageType.Error);
                        break;
                    case ControlEntryState.NoView:
                        EditorGUILayout.HelpBox("Вида нет.", MessageType.Info);
                        break;
                }
            }

            SirenixEditorGUI.EndFadeGroup();
            SirenixEditorGUI.EndBox();
        }

        /// <summary>Сворачиватель заголовка коробки высотой <see cref="HeaderHeight"/>.</summary>
        private static bool DrawHeaderFoldout(bool expanded, string title)
        {
            var rect = EditorGUILayout.GetControlRect(false, HeaderHeight, GUILayout.Width(EditorGUIUtility.labelWidth));
            return SirenixEditorGUI.Foldout(rect, expanded, new GUIContent(title));
        }

        private static void DrawHeaderLabel(string text) =>
            GUILayout.Label(text, HeaderLabelStyle, GUILayout.Height(HeaderHeight));

        private static void DrawHeaderPing(Object target)
        {
            if (GUILayout.Button("Ping", EditorStyles.miniButton, GUILayout.Width(40), GUILayout.Height(HeaderHeight)))
                EditorGUIUtility.PingObject(target);
        }

        #endregion
    }
}
#endif
