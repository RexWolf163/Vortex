using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.Core.MaskSystem;
using Vortex.Core.ResourceSyncSystem.Bus;
using Vortex.Sdk.BannersSystem.Controllers;
using Vortex.Sdk.BannersSystem.Model;
using Vortex.Sdk.BannersSystem.Presets;
using Object = UnityEngine.Object;

namespace Vortex.Sdk.BannersSystem.Bus
{
    /// <summary>
    /// Шина пакета баннеров: событие клика по баннеру; для вьюшек пакета — доступ к основной логике
    /// с получением записи кэша.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Состояние (пресет, готовность кэша, контроллер) пишет только самозапуск пакета; признак готовности
    /// только открывается.</item>
    /// <item>Статика сбрасывается при каждом входе в игру (<c>SubsystemRegistration</c>) — и без перезагрузки
    /// домена.</item>
    /// </list>
    /// </remarks>
    public static class BannersBus
    {
        private const string LogTag = "[Banners]";

        /// <summary>
        /// Нажат баннер ротатора или одиночной вьюшки: ключ баннера. Поднимается до перехода по ссылке; клик по
        /// точке выбора не поднимает. Исключение подписчика пишется в лог и не мешает остальным.
        /// </summary>
        public static event Action<string> OnClick;

        /// <summary>Пресет пакета.</summary>
        internal static BannerSetPreset Preset { get; private set; }

        /// <summary>Готов ли кэш ResourceSync.</summary>
        internal static bool IsCacheReady { get; private set; }

        /// <summary>Контроллер основной логики; вьюшки обращаются к нему только через фасады шины.</summary>
        private static IBannerSetController Controller { get; set; }

        /// <summary>Поднять событие клика: каждый подписчик изолирован, его исключение — ошибка в лог.</summary>
        internal static void RaiseClick(string key)
        {
            var handlers = OnClick;
            if (handlers == null)
                return;

            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<string>)handler).Invoke(key);
                }
                catch (Exception exception)
                {
                    Debug.LogError($"{LogTag} Исключение подписчика OnClick " +
                                   $"{handler.Method.DeclaringType?.Name}.{handler.Method.Name} (ключ «{key}»): {exception}");
                }
            }
        }

        /// <summary>Итоговый набор ротатора с фильтром (<see cref="IBannerSetController.BuildSet"/>).</summary>
        internal static IReadOnlyList<Banner> BuildSet(IReadOnlyList<Mask> white, IReadOnlyList<Mask> black,
            List<Object> owned) =>
            Controller.BuildSet(Preset, ReadEntry(), white, black, owned);

        /// <summary>Баннер одиночной вьюшки (<see cref="IBannerSetController.TryBuildSingle"/>).</summary>
        internal static bool TryBuildSingle(string key, BannerFallbackMode fallback, List<Object> owned,
            out Banner banner) =>
            Controller.TryBuildSingle(Preset, ReadEntry(), key, fallback, owned, out banner);

        /// <summary>Освободить объекты вьюшки (<see cref="IBannerSetController.Release"/>).</summary>
        internal static void Release(List<Object> owned) => Controller.Release(owned);

        /// <summary>Пресет пакета — пишет самозапуск.</summary>
        internal static void Bind(BannerSetPreset preset) => Preset = preset;

        /// <summary>Контроллер основной логики — пишет самозапуск.</summary>
        internal static void BindController(IBannerSetController controller) => Controller = controller;

        /// <summary>Кэш ResourceSync готов — признак только открывается.</summary>
        internal static void MarkCacheReady() => IsCacheReady = true;

        // Получение записи (ТЗ 2.1 п.1): кэш не готов, ключ записи пуст или записи нет — null («данных нет»).
        private static string ReadEntry() =>
            IsCacheReady && !string.IsNullOrEmpty(Preset.ResourceKey) && ResourceSync.TryGet(Preset.ResourceKey, out var entry)
                ? entry
                : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            OnClick = null;
            Preset = null;
            IsCacheReady = false;
            Controller = null;
        }
    }
}
