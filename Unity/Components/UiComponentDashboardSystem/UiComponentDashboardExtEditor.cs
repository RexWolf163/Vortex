#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using Vortex.Unity.Components.Misc.Controls;

namespace Vortex.Unity.Components.UiComponentDashboardSystem
{
    /// <summary>
    /// Панель дашборда: шапка (Scan, ApplyAll, сортировка), список вложенных дашбордов, подписки редактора
    /// и перерисовка. Обход и актуальность индекса — <c>UiComponentDashboardExtEditor.Scan</c>, группы —
    /// <c>UiComponentDashboardExtEditor.Groups</c>.
    /// </summary>
    public partial class UiComponentDashboard
    {
        private const string InfoText =
            "Группы со скриптами управления статичны по осям этих скриптов — это константы вёрстки: значение " +
            "задаётся здесь и не меняется игрой. Группы с пометкой «динамическая» скриптов управления не имеют: " +
            "их содержимое выставляется снаружи кодом и отображает динамические данные.";

        /// <summary>Группа шапки: Scan и ApplyAll в одну строку.</summary>
        private const string HeaderButtonsGroup = "HeaderButtons";

        /// <summary>Перерисовка уже поставлена в очередь (не чаще раза за кадр редактора).</summary>
        private static bool _repaintQueued;

        /// <summary>Выделено больше одного объекта: панель показывает только подсказку.</summary>
        private static bool IsMultiSelection() => Selection.objects.Length > 1;

        /// <summary>Выделен один объект: панель рисуется целиком.</summary>
        private static bool IsSingleSelection() => !IsMultiSelection();

        /// <summary>Вложенные дашборды на момент последнего Layout — по ним рисуются все события прохода.</summary>
        [NonSerialized] private readonly List<UiComponentDashboard> _nestedSnapshot = new();

        [OnInspectorGUI, PropertyOrder(-100), ShowIf(nameof(IsMultiSelection))]
        private void DrawMultiSelectionHint() =>
            EditorGUILayout.HelpBox("Выберите один дашборд.", MessageType.Info);

        /// <summary>
        /// Каждый управляющий скрипт на объектах индекса один раз выставляет свою настройку на часть; цели
        /// помечаются изменёнными. Без Undo. Удалённые элементы индекса (до следующего Scan) и скрипты с пустой
        /// или чужой ссылкой на цель (их ошибка видна в группе) пропускаются — в чужие компоненты, в том числе
        /// вложенных дашбордов, ApplyAll не пишет. Каждый скрипт применяется ровно один раз — в проходе по своему
        /// целевому компоненту (элементы индекса уникальны), в том числе при нескольких UIComponent на одном объекте.
        /// </summary>
        [Button(ButtonSizes.Large), PropertyOrder(1), ShowIf(nameof(IsSingleSelection)),
         HorizontalGroup(HeaderButtonsGroup, Order = 0)]
        private void ApplyAll()
        {
            foreach (var component in index)
            {
                if (component == null)
                    continue;

                foreach (var behaviour in component.GetComponents<MonoBehaviour>())
                {
                    if (behaviour is not IUIComponentControl control || control.Target != component)
                        continue;
                    control.Apply();
                    control.Target.SetDirty();
                }
            }
        }

        /// <summary>Пояснение шапки (ТЗ 4): «константы вёрстки» против «динамики».</summary>
        [OnInspectorGUI, PropertyOrder(2.5f), ShowIf(nameof(IsSingleSelection)), InfoBox(InfoText)]
        private void DrawInfo()
        {
        }

        /// <summary>
        /// Список вложенных дашбордов (скрыт, если их нет). Снимок берётся на Layout: запись <c>nested</c> в событии
        /// клика (Scan) не меняет число контролов посреди прохода.
        /// </summary>
        [OnInspectorGUI, PropertyOrder(3), ShowIf(nameof(IsSingleSelection))]
        private void DrawNested()
        {
            if (Event.current.type == EventType.Layout)
            {
                _nestedSnapshot.Clear();
                _nestedSnapshot.AddRange(nested);
            }

            if (_nestedSnapshot.Count == 0)
                return;

            EditorGUILayout.LabelField("Вложенные дашборды", EditorStyles.boldLabel);
            foreach (var dashboard in _nestedSnapshot)
            {
                if (dashboard == null)
                {
                    EditorGUILayout.LabelField("— удалён (нажмите Scan) —", EditorStyles.miniLabel);
                    continue;
                }

                if (GUILayout.Button(dashboard.name))
                    Selection.activeObject = dashboard;
            }
        }

        /// <summary>
        /// Открытых инспекторов этого дашборда: подписки и кэш общие для всех, снимаются при закрытии последнего.
        /// </summary>
        [NonSerialized] private int _inspectorCount;

        /// <summary>Подписаться на события редактора; повторный вызов без отписки подписки не задваивает.</summary>
        [OnInspectorInit]
        private void SubscribeEditorEvents()
        {
            _inspectorCount++;
            Undo.undoRedoPerformed -= MarkChanged;
            ObjectChangeEvents.changesPublished -= OnChangesPublished;
            Undo.undoRedoPerformed += MarkChanged;
            ObjectChangeEvents.changesPublished += OnChangesPublished;
            MarkChanged();
        }

        /// <summary>
        /// Закрылся инспектор: при закрытии последнего — отписаться и освободить кэш. Лишний вызов (Odin может
        /// звать освобождение несколько раз) счётчик ниже нуля не опускает.
        /// </summary>
        [OnInspectorDispose]
        private void UnsubscribeEditorEvents()
        {
            if (_inspectorCount > 0)
                _inspectorCount--;
            if (_inspectorCount > 0)
                return;

            Undo.undoRedoPerformed -= MarkChanged;
            ObjectChangeEvents.changesPublished -= OnChangesPublished;
            DisposeSerialized();
        }

        private void OnChangesPublished(ref ObjectChangeEventStream stream) => MarkChanged();

        /// <summary>Индекс и группы устарели: пересчитать при следующей отрисовке и запросить перерисовку.</summary>
        private void MarkChanged()
        {
            _staleDirty = true;
            _groupsDirty = true;
            QueueRepaint();
        }

        private static void QueueRepaint()
        {
            if (_repaintQueued)
                return;

            _repaintQueued = true;
            EditorApplication.delayCall += () =>
            {
                _repaintQueued = false;
                InternalEditorUtility.RepaintAllViews();
            };
        }
    }
}
#endif
