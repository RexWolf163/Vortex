#if UNITY_EDITOR && USING_VORTEX_RESOURCE_SYNC
using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.EditorTools.Elements;
using Vortex.Unity.ResourceSyncSystem.Attributes;
using Vortex.Unity.ResourceSyncSystem.Controllers;
using Vortex.Unity.ResourceSyncSystem.Presets;

namespace Vortex.Unity.ResourceSyncSystem.Editor
{
    /// <summary>
    /// Odin-отрисовщик <see cref="ResourceKeyAttribute"/>: выпадающий список ключей провайдеров действующего ассета
    /// настроек, отфильтрованный по виду содержимого. Значение вне списка рисуется с пометкой; «×» очищает поле.
    /// </summary>
    /// <remarks>
    /// Ассетов нет — список пуст. Действующих ассетов больше одного — ошибка в лог и исключение на каждом событии
    /// отрисовки: источник ключей не определён, это ошибка настройки (повтор — по задумке). Значение поля
    /// отрисовщик сам не меняет.
    /// </remarks>
    public sealed class ResourceKeyAttributeDrawer : OdinAttributeDrawer<ResourceKeyAttribute, string>
    {
        private const double CacheTtlSeconds = 1.0;
        private const float ClearButtonWidth = 20f;

        // Пары «ключ, вид» действующего ассета без фильтра — общие для всех полей; фильтр по виду — в кэше каждого поля.
        private static (string Key, Type Kind)[] _entries;
        private static double _entriesTime;

        // Ключи этого поля после фильтра по виду; null — фильтр ещё не считался
        private string[] _keys;

        // Время последнего пересчёта фильтра (EditorApplication.timeSinceStartup)
        private double _keysTime;

        protected override void DrawPropertyLayout(GUIContent label)
        {
            var rect = EditorGUILayout.GetControlRect();
            if (label != null)
                rect = EditorGUI.PrefixLabel(rect, label);

            var entries = GetEntries();
            var keys = GetKeys(entries);

            var current = ValueEntry.SmartValue;
            var isEmpty = string.IsNullOrEmpty(current);
            if (!isEmpty)
            {
                var clearRect = new Rect(rect.xMax - ClearButtonWidth, rect.y, ClearButtonWidth, rect.height);
                rect.width -= ClearButtonWidth + 2f;
                if (GUI.Button(clearRect, "×"))
                {
                    ValueEntry.SmartValue = string.Empty;
                    return;
                }
            }

            var currentIndex = isEmpty ? -1 : Array.IndexOf(keys, current);
            var placeholder = !isEmpty && currentIndex < 0 ? Mark(entries, current) : null;
            DrawingUtility.DrawSelector(rect, current, keys, value => ValueEntry.SmartValue = value,
                currentIndex, placeholder);
        }

        // Фильтр ключей по виду поля: первый — сразу, дальше — не чаще раза в CacheTtlSeconds
        private string[] GetKeys((string Key, Type Kind)[] entries)
        {
            var now = EditorApplication.timeSinceStartup;
            if (_keys != null && now - _keysTime < CacheTtlSeconds)
                return _keys;

            var kind = Attribute.ContentKind;
            _keys = entries.Where(entry => kind.IsAssignableFrom(entry.Kind)).Select(entry => entry.Key)
                .Distinct(StringComparer.Ordinal).ToArray();
            _keysTime = now;
            return _keys;
        }

        private static string Mark(IEnumerable<(string Key, Type Kind)> entries, string current)
        {
            foreach (var entry in entries)
                if (string.Equals(entry.Key, current, StringComparison.Ordinal))
                    return $"{current} [вид {entry.Kind.Name}]";
            return $"{current} [нет в ResourceSyncSettings]";
        }

        private static (string Key, Type Kind)[] GetEntries()
        {
            var now = EditorApplication.timeSinceStartup;
            if (_entries != null && now - _entriesTime <= CacheTtlSeconds)
                return _entries;

            var paths = ResourceSyncSettingsFinder.ActivePaths();
            if (paths.Count > 1)
            {
                var text = $"[ResourceSync] {ResourceSyncSettingsController.CountError(paths)}";
                Debug.LogError(text);
                throw new InvalidOperationException(text);
            }

            var entries = new List<(string Key, Type Kind)>();
            if (paths.Count == 1)
            {
                var settings = AssetDatabase.LoadAssetAtPath<ResourceSyncSettings>(paths[0]);
                foreach (var provider in settings.Providers)
                    if (provider != null && !string.IsNullOrEmpty(provider.Key))
                        entries.Add((provider.Key, provider.ContentKind));
            }

            _entries = entries.ToArray();
            _entriesTime = now;
            return _entries;
        }
    }
}
#endif
