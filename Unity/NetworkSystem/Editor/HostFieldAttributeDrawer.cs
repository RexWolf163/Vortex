#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.EditorTools.Elements;
using Vortex.Unity.NetworkSystem.Attributes;
using Vortex.Unity.NetworkSystem.Config;

namespace Vortex.Unity.NetworkSystem.Editor
{
    /// <summary>
    /// Odin-drawer для <see cref="HostFieldAttribute"/>: выпадающий список имён хостов. Поле внутри ассета
    /// настроек связи берёт имена из его общего списка; любое другое — из общих списков всех ассетов настроек
    /// связи проекта. Имя, которого нет в списке, рисуется красным с пометкой; «×» очищает поле.
    /// </summary>
    public sealed class HostFieldAttributeDrawer : OdinAttributeDrawer<HostFieldAttribute, string>
    {
        private const double CacheTtlSeconds = 1.0;
        private const float ClearButtonWidth = 20f;

        // Имена из всех ассетов: поиск ассетов на каждый OnGUI дорог, настройки меняются редко.
        // Сброс по времени — правка ассета видна через секунду.
        private static string[] _projectNames;
        private static double _projectNamesTime;

        protected override void DrawPropertyLayout(GUIContent label)
        {
            var rect = EditorGUILayout.GetControlRect();
            if (label != null)
                rect = EditorGUI.PrefixLabel(rect, label);

            var names = GetNames();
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

            var currentIndex = isEmpty ? -1 : Array.IndexOf(names, current);
            var placeholder = !isEmpty && currentIndex < 0 ? $"{current} [нет в настройках связи]" : null;
            DrawingUtility.DrawSelector(rect, current, names, value => ValueEntry.SmartValue = value,
                currentIndex, placeholder);
        }

        private string[] GetNames()
        {
            if (Property.Tree.WeakTargets.Count > 0 && Property.Tree.WeakTargets[0] is NetworkSettingsAsset asset)
                return Distinct(asset.HostNames);

            var now = EditorApplication.timeSinceStartup;
            if (_projectNames != null && now - _projectNamesTime <= CacheTtlSeconds)
                return _projectNames;

            var names = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(NetworkSettingsAsset)))
            {
                var settings = AssetDatabase.LoadAssetAtPath<NetworkSettingsAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (settings != null)
                    names.AddRange(settings.HostNames);
            }

            _projectNames = Distinct(names);
            _projectNamesTime = now;
            return _projectNames;
        }

        private static string[] Distinct(IEnumerable<string> names) =>
            names.Where(name => !string.IsNullOrEmpty(name)).Distinct(StringComparer.Ordinal).ToArray();
    }
}
#endif
