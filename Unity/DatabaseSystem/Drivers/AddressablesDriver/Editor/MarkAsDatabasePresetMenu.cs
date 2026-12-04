#if UNITY_EDITOR && ENABLE_ADDRESSABLES
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.DatabaseSystem.Presets;
using Object = UnityEngine.Object;

namespace Vortex.Unity.DatabaseSystem.Drivers.AddressablesDriver.Editor
{
    /// <summary>
    /// Пункт «Mark as DatabasePreset» — в контекстном меню ассетов (окно Project) и в меню инспектора ассета.
    /// Приводит выделенные пресеты базы (<see cref="IRecordPreset"/>) к правилу пресета базы
    /// (<see cref="DatabasePresetAddressables.MarkAsDatabasePresets"/>): своя запись в Addressables, ровно одна метка
    /// базы, группа базы из <c>DatabaseSettings</c> (не задана — новая запись в группе по умолчанию, существующая
    /// остаётся в своей). Доступен, только когда активен Addressables-драйвер базы и метка задана.
    /// </summary>
    public static class MarkAsDatabasePresetMenu
    {
        private const string ItemName = "Mark as DatabasePreset";
        private const string AssetsMenuPath = "Assets/" + ItemName;
        private const string InspectorMenuPath = "CONTEXT/ScriptableObject/" + ItemName;

        /// <summary>Окно Project: пометить все выделенные пресеты базы.</summary>
        [MenuItem(AssetsMenuPath, false, 2000)]
        private static void MarkSelected() => Mark(Selection.objects.Where(o => o is IRecordPreset));

        [MenuItem(AssetsMenuPath, true)]
        private static bool CanMarkSelected() => IsAvailable() && Selection.objects.Any(o => o is IRecordPreset);

        /// <summary>Меню инспектора ассета: пометить этот пресет базы.</summary>
        [MenuItem(InspectorMenuPath)]
        private static void MarkContext(MenuCommand command) => Mark(new[] { command.context });

        [MenuItem(InspectorMenuPath, true)]
        private static bool CanMarkContext(MenuCommand command) =>
            IsAvailable() && command.context is IRecordPreset && EditorUtility.IsPersistent(command.context);

        /// <summary>Активен Addressables-драйвер базы, и в настройках задан лейбл базы.</summary>
        private static bool IsAvailable() =>
            DatabasePresetAddressables.IsDriverActive && DatabasePresetAddressables.Labels.Length > 0;

        /// <summary>Привести ассеты к правилу пресета базы.</summary>
        private static void Mark(IEnumerable<Object> assets)
        {
            try
            {
                var skipped = new List<string>();
                DatabasePresetAddressables.MarkAsDatabasePresets(assets.Select(AssetDatabase.GetAssetPath), skipped);
                if (skipped.Count > 0)
                    Debug.LogWarning($"[DatabaseDriver] Не помечено {skipped.Count}:\n{string.Join("\n", skipped)}");
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"[DatabaseDriver] {e.Message}");
            }
        }
    }
}
#endif
