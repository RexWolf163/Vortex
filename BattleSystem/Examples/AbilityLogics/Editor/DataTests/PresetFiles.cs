using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Editor.DataTests
{
    /// <summary>Пресеты одного типа среди ассетов проекта — общий обход проверок этого пакета</summary>
    internal static class PresetFiles
    {
        /// <summary>Пути пресетов точного типа, кроме исключённых папок, по порядку</summary>
        /// <typeparam name="T">Тип пресета</typeparam>
        /// <param name="settings">Настройки проверок данных</param>
        internal static IReadOnlyCollection<string> Collect<T>(DataTestsSettings settings) where T : ScriptableObject
        {
            var paths = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                // Поиск идёт по короткому имени: в проекте есть одноимённый пресет другого пространства имён
                if (AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(T) && !ProjectFiles.IsExcluded(path, settings))
                    paths.Add(path);
            }

            return paths;
        }
    }
}
