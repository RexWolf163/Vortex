using System;
using System.Collections.Generic;
using UnityEditor;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;

namespace Vortex.BattleSystem.Examples.DataTests
{
    /// <summary>Поиск пресетов среди ассетов проекта</summary>
    internal static class PresetFiles
    {
        /// <summary>Пути пресетов точных типов, кроме исключённых папок, по порядку</summary>
        /// <param name="types">Типы пресетов</param>
        /// <param name="settings">Настройки проверок данных</param>
        internal static IReadOnlyCollection<string> Collect(IEnumerable<Type> types, DataTestsSettings settings)
        {
            var paths = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var type in types)
            foreach (var guid in AssetDatabase.FindAssets($"t:{type.Name}"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                // Поиск идёт по короткому имени: в проекте есть одноимённый пресет другого пространства имён
                if (AssetDatabase.GetMainAssetTypeAtPath(path) == type && !ProjectFiles.IsExcluded(path, settings))
                    paths.Add(path);
            }

            return paths;
        }
    }
}
