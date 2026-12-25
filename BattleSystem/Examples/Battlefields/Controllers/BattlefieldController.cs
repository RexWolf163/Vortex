using System;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battlefields.Model;
using Vortex.BattleSystem.Examples.Battlefields.Settings;
using Vortex.BattleSystem.ImpactRules.Settings;
using Vortex.Core.AssetHandleSystem;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.Examples.Battlefields.Controllers
{
    /// <summary>
    /// Отдаёт ссылку на префаб фона по ключу поля.
    /// </summary>
    /// <remarks>
    /// Фон показывает UI боя: ключ берёт из <see cref="BattlefieldData"/> идущего боя, префаб загружает и отпускает
    /// сам.
    /// </remarks>
    public static class BattlefieldController
    {
        private const string Source = "BattleSystem.Examples.Battlefields";

        /// <summary>
        /// Ссылка на префаб поля. Одна на все вызовы с этим ключом, поэтому загружает и отпускает её один владелец, а
        /// отпускает — только после окончания загрузки
        /// </summary>
        /// <param name="key">Ключ поля; регистр важен. Пустой ключ боя без фона сюда не передают</param>
        /// <returns>
        /// <c>null</c> — поля с таким ключом нет или способ загрузки не выбран: причина в логе. Указан ли в ссылке сам
        /// префаб, здесь не проверяется: это делает самопроверка настроек
        /// </returns>
        /// <exception cref="InvalidOperationException">Нет ассета настроек или их несколько</exception>
        public static AssetHandle<GameObject> GetPrefab(string key)
        {
            var battlefield = LoadSettings().Find(key);
            if (battlefield == null)
            {
                Error($"Поля боя «{key}» в настройках нет.");
                return null;
            }

            if (battlefield.Prefab == null)
                Error($"У поля боя «{key}» не задана ссылка на префаб.");
            return battlefield.Prefab;
        }

        private static BattleSystemBattlefieldsSettings LoadSettings()
        {
            var settings = SettingsAssetFinder.Find<BattleSystemBattlefieldsSettings>(out var problem);
            return settings != null ? settings : throw new InvalidOperationException(problem);
        }

        private static void Error(string message) => Log.Print(LogLevel.Error, message, Source);
    }
}
