using System.Globalization;
using UnityEngine;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Sdk.Core.GameCore;
using Vortex.Unity.SaveSystem.Presets;

namespace Vortex.Sdk.PlayTime
{
    /// <summary>
    /// Время прохождения в метаданных сейва: на каждом запросе сохранения (<see cref="SaveController.OnSaveRequest"/>)
    /// пишет метаблок <see cref="SaveSettings.PlayTimeMetaKey"/> — <see cref="GameController.PlayTime"/> на момент
    /// запроса, целые секунды строкой в инвариантной культуре.
    /// <list type="bullet">
    /// <item>Источник — счётчик <see cref="GameController"/>: время в состоянии Play с учётом незавершённого отрезка;
    /// своего счётчика нет.</item>
    /// <item>Выключенный кнопкой в <c>SaveSettings</c> блок отбрасывает драйвер сейвов.</item>
    /// </list>
    /// </summary>
    public static class PlayTimeSaveMeta
    {
        [RuntimeInitializeOnLoadMethod]
        private static void Init()
        {
            SaveController.OnSaveRequest -= AddMeta;
            SaveController.OnSaveRequest += AddMeta;
        }

        private static void AddMeta() =>
            SaveController.AddMeta(SaveSettings.PlayTimeMetaKey,
                ((long)GameController.PlayTime.TotalSeconds).ToString(CultureInfo.InvariantCulture));
    }
}
