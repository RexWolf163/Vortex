#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities.Editor;
using UnityEngine;

namespace Vortex.Sdk.Choreography.Model
{
    /// <summary>
    /// Редакторные операции со структурой точек: добавление в конец, сдвиг, удаление — с картой индексов
    /// «старый → новый», применяемой ко всем цепочкам; привязка цепочек к схеме для выпадашек.
    /// </summary>
    /// <remarks>
    /// Структуру словаря меняют только свои кнопки (список — только для чтения: без перетаскивания и стандартных
    /// добавления/удаления); точка <see cref="DefaultPointIndex"/> выключена и без кнопок. Каждая операция отложена
    /// до перерисовки, записывается в Undo и помечает корень сериализации изменённым.
    /// Удалённая точка в цепочках становится −1 (её ловит самопроверка); индексы вне карты не трогаются —
    /// загруженные данные не исправляются. Добавление индексов не пересчитывает: старый индекс за краем словаря
    /// после добавления может стать годным.
    /// При выделении нескольких объектов кнопки правят только схему первого выделенного, остальные не меняются.
    /// </remarks>
    public sealed partial class ChoreographyScheme
    {
        private const string NewPointPrefix = "Point ";

        /// <summary>Кнопка «+» в заголовке списка точек</summary>
        private void DrawPointsTitleBar(InspectorProperty property)
        {
            if (SirenixEditorGUI.ToolbarButton(new GUIContent("+", "Добавить точку в конец словаря")))
                EditDelayed(property, "Add choreography point", AddPoint);
        }

        /// <summary>Начало строки точки: строка в ряд с кнопками; нулевая точка выключена</summary>
        private void BeginPointRow(int index)
        {
            GUILayout.BeginHorizontal();
            GUIHelper.PushGUIEnabled(GUI.enabled && index != DefaultPointIndex);
        }

        /// <summary>Конец строки точки: кнопки сдвига и удаления (у нулевой точки их нет)</summary>
        private void EndPointRow(InspectorProperty property, int index)
        {
            GUIHelper.PopGUIEnabled();

            if (index != DefaultPointIndex)
            {
                if (RowButton("▲", "Сдвинуть вверх", index > DefaultPointIndex + 1))
                    EditDelayed(property, "Move choreography point", () => MovePoint(index, index - 1));
                if (RowButton("▼", "Сдвинуть вниз", index < points.Length - 1))
                    EditDelayed(property, "Move choreography point", () => MovePoint(index, index + 1));
                if (RowButton("✕", "Удалить точку; её шаги в цепочках станут −1", true))
                    EditDelayed(property, "Remove choreography point", () => RemovePoint(index));
            }

            GUILayout.EndHorizontal();
        }

        /// <summary>Цепочкам — ссылку на схему-владельца: источник имён для выпадашек</summary>
        private void BindChains()
        {
            foreach (var chain in chains)
                chain.EditorBind(this);
        }

        private static bool RowButton(string text, string tooltip, bool enabled)
        {
            GUIHelper.PushGUIEnabled(GUI.enabled && enabled);
            var pressed = GUILayout.Button(new GUIContent(text, tooltip), GUILayout.Width(22));
            GUIHelper.PopGUIEnabled();
            return pressed;
        }

        /// <summary>Правка структуры — после перерисовки, с записью в Undo и пометкой изменения</summary>
        private static void EditDelayed(InspectorProperty property, string undoName, Action operation) =>
            property.Tree.DelayActionUntilRepaint(() =>
            {
                property.RecordForUndo(undoName);
                operation();
                property.MarkSerializationRootDirty();
            });

        /// <summary>Точка в конец словаря; в пустой словарь — нулевая точка. Индексы цепочек не меняются</summary>
        private void AddPoint()
        {
            var added = new string[points.Length + 1];
            Array.Copy(points, added, points.Length);
            added[points.Length] = points.Length == 0 ? DefaultPointName : UniquePointName();
            points = added;
        }

        /// <summary>Обмен соседних точек (обе — не нулевая) и пересчёт цепочек</summary>
        private void MovePoint(int from, int to)
        {
            (points[from], points[to]) = (points[to], points[from]);
            ApplyPointMap(BuildSwapMap(points.Length, from, to));
        }

        /// <summary>Удаление точки (не нулевой) и пересчёт цепочек: её шаги — −1</summary>
        private void RemovePoint(int index)
        {
            var map = BuildRemoveMap(points.Length, index);
            var left = new string[points.Length - 1];
            for (var i = 0; i < points.Length; i++)
                if (map[i] >= 0)
                    left[map[i]] = points[i];
            points = left;
            ApplyPointMap(map);
        }

        private void ApplyPointMap(int[] map)
        {
            foreach (var chain in chains)
                chain.EditorRemap(map);
        }

        /// <summary>Карта «старый индекс → новый» при обмене двух точек</summary>
        private static int[] BuildSwapMap(int count, int a, int b)
        {
            var map = new int[count];
            for (var i = 0; i < count; i++)
                map[i] = i;
            map[a] = b;
            map[b] = a;
            return map;
        }

        /// <summary>Карта «старый индекс → новый» при удалении точки: удалённая — −1, следующие — на 1 меньше</summary>
        private static int[] BuildRemoveMap(int count, int removed)
        {
            var map = new int[count];
            for (var i = 0; i < count; i++)
                map[i] = i < removed ? i : i == removed ? -1 : i - 1;
            return map;
        }

        /// <summary>Имя «Point N», не занятое в словаре (сравнение Ordinal); N начинается с числа точек</summary>
        private string UniquePointName()
        {
            var names = new HashSet<string>(points, StringComparer.Ordinal);
            var number = points.Length;
            while (names.Contains(NewPointPrefix + number))
                number++;
            return NewPointPrefix + number;
        }
    }
}
#endif
