#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Vortex.Sdk.BannersSystem.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.Sdk.BannersSystem.Presets
{
    /// <summary>
    /// Самопроверка пресета (только чтение): правила дефолтного набора, обязательность ключа провайдера файлов при
    /// заданном ключе записи, наличие читателя картинок и его замечания.
    /// </summary>
    /// <remarks>
    /// Правила годности ключа и ссылки — правила формата записи (<see cref="BannerEntryFormat"/>), те же, что у
    /// конструктора <see cref="Banner"/>; П3 — <see cref="IsFileKeyMissing"/>, то же правило, что у запуска
    /// синхронизации. Число ассетов пресета здесь не проверяется.
    /// </remarks>
    public sealed partial class BannerSetPreset : ISelfCheck
    {
        /// <inheritdoc />
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            issues.AddResourcesDuplicates(this);
            var seenKeys = new HashSet<string>(StringComparer.Ordinal);

            for (var i = 0; i < banners.Length; i++)
            {
                var entry = banners[i];
                var path = $"{nameof(banners)}[{i}]";

                if (!BannerEntryFormat.IsValidKey(entry.Key))
                    issues.Add(new SelfCheckIssue($"{path}.key", SelfCheckIssueKind.Error,
                        $"ключ «{entry.Key}» пуст или содержит «,»."));
                else if (!seenKeys.Add(entry.Key))
                    issues.Add(new SelfCheckIssue($"{path}.key", SelfCheckIssueKind.Error,
                        $"ключ «{entry.Key}» повторяется."));

                if (entry.Image == null)
                    issues.Add(new SelfCheckIssue($"{path}.image", SelfCheckIssueKind.Error,
                        "основная картинка не задана."));

                if (!BannerEntryFormat.IsValidLink(entry.Link))
                    issues.Add(new SelfCheckIssue($"{path}.link", SelfCheckIssueKind.Error,
                        $"ссылка «{entry.Link}» пуста или не абсолютный адрес http/https."));
            }

            if (IsFileKeyMissing)
                issues.Add(new SelfCheckIssue(nameof(fileResourceKey), SelfCheckIssueKind.Error,
                    "ключ провайдера файлов не задан при заданном ключе записи — синхронизация выключена."));

            if (imageReader == null)
                issues.Add(new SelfCheckIssue(nameof(imageReader), SelfCheckIssueKind.Error,
                    "читатель картинок не задан — подтверждённая запись не прочитается."));
            issues.AddNested(nameof(imageReader), imageReader);
            return issues;
        }
    }
}
#endif
