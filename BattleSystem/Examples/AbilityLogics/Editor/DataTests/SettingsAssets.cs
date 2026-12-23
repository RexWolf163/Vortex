using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Editor.DataTests
{
    /// <summary>Ассет настроек чужого пакета для проверки: загрузка, находка «ассета нет», место находки</summary>
    internal static class SettingsAssets
    {
        /// <summary>Категория «ассета нет»; проверка объявляет её среди своих</summary>
        internal static readonly FindingCategory NoAsset = new("no-settings-asset", "Нет ассета настроек",
            FindingSeverity.Error);

        /// <summary>Загрузить ассет; его нет — дописать находку</summary>
        /// <typeparam name="T">Тип ассета</typeparam>
        /// <param name="findings">Находки — дописываются в конец</param>
        /// <param name="resourcePath">Путь в Resources</param>
        /// <param name="asset">Ассет; null — его нет</param>
        internal static bool TryLoad<T>(List<CheckFinding> findings, string resourcePath, out T asset)
            where T : ScriptableObject
        {
            asset = Resources.Load<T>(resourcePath);
            if (asset != null)
                return true;
            findings.Add(new CheckFinding(
                new FindingLocation($"Resources/{resourcePath}", 0, typeof(T).Name, string.Empty), typeof(T).Name, null,
                NoAsset.Id, "ассет не найден — проверять нечего"));
            return false;
        }

        /// <summary>Место находки в ассете</summary>
        /// <param name="asset">Ассет</param>
        /// <param name="property">Свойство</param>
        internal static FindingLocation Locate(ScriptableObject asset, string property) =>
            new(AssetDatabase.GetAssetPath(asset), 0, asset.GetType().Name, property);
    }
}
