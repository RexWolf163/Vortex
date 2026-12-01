using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.Core.MaskSystem;
using Vortex.Sdk.BannersSystem.Model;
using Vortex.Sdk.BannersSystem.Presets;
using Object = UnityEngine.Object;

namespace Vortex.Sdk.BannersSystem.Controllers
{
    /// <summary>
    /// Основная логика пакета: получение записи (ТЗ 2.1), слияние и порядок (2.2), фильтр ротатора (2.3),
    /// одиночный баннер (2.4), владение объектами записи.
    /// </summary>
    /// <remarks>
    /// Без состояния. Объекты баннеров записи, попавших в результат, передаются в <c>owned</c> вьюшки; объекты
    /// выпавших при слиянии, фильтре или поиске ключа уничтожаются сразу. Спрайты пресета не уничтожаются никогда.
    /// </remarks>
    internal sealed class BannerSetController : IBannerSetController
    {
        private const string LogTag = "[Banners]";

        /// <inheritdoc />
        public IReadOnlyList<Banner> BuildSet(BannerSetPreset preset, string entry, IReadOnlyList<Mask> white,
            IReadOnlyList<Mask> black, List<Object> owned)
        {
            var defaults = PresetBanners(preset);
            var record = ReadRecord(preset, entry, out var order);
            if (record == null)
                return Filter(defaults, white, black);

            IReadOnlyList<Banner> result;
            try
            {
                result = Filter(Merge(defaults, record, order, preset.Mode), white, black);
            }
            catch
            {
                // Исключение на неверной настройке (fast-fail) не должно оставлять объекты записи без владельца:
                // уничтожить все, owned не трогать.
                foreach (var banner in record)
                    DestroyObjects(banner);
                throw;
            }

            Distribute(record, result, owned);
            return result;
        }

        /// <inheritdoc />
        public bool TryBuildSingle(BannerSetPreset preset, string entry, string key, BannerFallbackMode fallback,
            List<Object> owned, out Banner banner)
        {
            var record = ReadRecord(preset, entry, out _);
            Banner found = null;
            if (record != null)
                foreach (var candidate in record)
                    if (string.Equals(candidate.Key, key, StringComparison.Ordinal))
                        found = candidate;

            if (record != null)
                Distribute(record, found == null ? Array.Empty<Banner>() : new[] { found }, owned);

            if (found != null)
            {
                banner = found;
                return true;
            }

            banner = null;
            foreach (var entryPreset in preset.Banners)
            {
                if (!string.Equals(entryPreset.Key, key, StringComparison.Ordinal))
                    continue;
                if (fallback != BannerFallbackMode.ShowPreset)
                    return false;
                banner = entryPreset.ToBanner();
                return true;
            }

            Debug.LogError($"{LogTag} ключ одиночного баннера «{key}» не найден ни в записи, ни в пресете.", preset);
            return false;
        }

        /// <inheritdoc />
        public void Release(List<Object> owned)
        {
            foreach (var obj in owned)
                Object.Destroy(obj);
            owned.Clear();
        }

        // Годная запись или null («данных нет» либо отказ — ошибка в лог с ключом записи и причиной).
        private static IReadOnlyList<Banner> ReadRecord(BannerSetPreset preset, string entry,
            out IReadOnlyList<string> order)
        {
            order = null;
            if (entry == null)
                return null;
            if (BannerRecordParser.TryParse(entry, preset.ImageReader, out var banners, out order, out var error))
                return banners;

            Debug.LogError($"{LogTag} запись «{preset.ResourceKey}» отвергнута: {error}.", preset);
            return null;
        }

        private static IReadOnlyList<Banner> PresetBanners(BannerSetPreset preset)
        {
            var result = new Banner[preset.Banners.Count];
            for (var i = 0; i < result.Length; i++)
                result[i] = preset.Banners[i].ToBanner();
            return result;
        }

        // ТЗ 2.2: состав по режиму (замена — баннером целиком), затем порядок: order → запись вне order по ключу
        // (порядковое сравнение) → пресет вне order в порядке пресета.
        private static IReadOnlyList<Banner> Merge(IReadOnlyList<Banner> defaults, IReadOnlyList<Banner> record,
            IReadOnlyList<string> order, BannerMergeMode mode)
        {
            var recordByKey = new Dictionary<string, Banner>(StringComparer.Ordinal);
            foreach (var banner in record)
                recordByKey.Add(banner.Key, banner);

            var composition = new Dictionary<string, Banner>(StringComparer.Ordinal);
            if (mode == BannerMergeMode.ReplaceAll)
            {
                foreach (var banner in record)
                    composition.Add(banner.Key, banner);
            }
            else
            {
                foreach (var banner in defaults)
                    composition.Add(banner.Key, recordByKey.TryGetValue(banner.Key, out var replace) ? replace : banner);
                if (mode == BannerMergeMode.ReplaceByKeyAddNew)
                    foreach (var banner in record)
                        composition.TryAdd(banner.Key, banner);
            }

            var result = new List<Banner>(composition.Count);
            var placed = new HashSet<string>(StringComparer.Ordinal);
            if (order != null)
                foreach (var key in order)
                    if (composition.TryGetValue(key, out var banner) && placed.Add(key))
                        result.Add(banner);

            var recordRest = new List<Banner>();
            foreach (var banner in composition.Values)
                if (!placed.Contains(banner.Key) && recordByKey.TryGetValue(banner.Key, out var fromRecord) &&
                    ReferenceEquals(fromRecord, banner))
                    recordRest.Add(banner);
            recordRest.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            foreach (var banner in recordRest)
            {
                placed.Add(banner.Key);
                result.Add(banner);
            }

            // В составе только незаменённые баннеры пресета; при полной замене пресета в составе нет вовсе.
            foreach (var banner in defaults)
                if (composition.TryGetValue(banner.Key, out var inComposition) &&
                    ReferenceEquals(inComposition, banner) && placed.Add(banner.Key))
                    result.Add(banner);

            return result;
        }

        // ТЗ 2.3 п.2: непустой белый — остаются совпавшие хотя бы с одной маской; непустой чёрный — убираются
        // совпавшие; чёрный сильнее белого; пустой список — фильтр выключен.
        private static IReadOnlyList<Banner> Filter(IReadOnlyList<Banner> set, IReadOnlyList<Mask> white,
            IReadOnlyList<Mask> black)
        {
            if (white.Count == 0 && black.Count == 0)
                return set;

            var result = new List<Banner>(set.Count);
            foreach (var banner in set)
                if ((white.Count == 0 || AnyMatch(white, banner.Key)) && !AnyMatch(black, banner.Key))
                    result.Add(banner);
            return result;
        }

        private static bool AnyMatch(IReadOnlyList<Mask> masks, string key)
        {
            foreach (var mask in masks)
                if (mask.IsMatch(key))
                    return true;
            return false;
        }

        // Объекты баннеров записи из результата — во владение вьюшки; остальных баннеров записи — уничтожить.
        private static void Distribute(IReadOnlyList<Banner> record, IReadOnlyList<Banner> result, List<Object> owned)
        {
            var kept = new HashSet<Banner>(result);
            foreach (var banner in record)
            {
                if (kept.Contains(banner))
                    AddObjects(banner, owned);
                else
                    DestroyObjects(banner);
            }
        }

        private static void AddObjects(Banner banner, List<Object> owned)
        {
            owned.Add(banner.Image);
            owned.Add(banner.Image.texture);
            if (ReferenceEquals(banner.Hover, banner.Image))
                return;
            owned.Add(banner.Hover);
            owned.Add(banner.Hover.texture);
        }

        private static void DestroyObjects(Banner banner)
        {
            var objects = new List<Object>(4);
            AddObjects(banner, objects);
            foreach (var obj in objects)
                Object.Destroy(obj);
        }
    }
}
