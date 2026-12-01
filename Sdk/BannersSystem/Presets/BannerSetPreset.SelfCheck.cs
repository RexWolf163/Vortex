#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Vortex.Sdk.BannersSystem.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.Sdk.BannersSystem.Presets
{
    /// <summary>
    /// Самопроверка пресета (только чтение): правила дефолтного набора и замечания читателя картинок.
    /// </summary>
    /// <remarks>
    /// Правила годности ключа и ссылки — те же, что у конструктора <see cref="Banner"/>. Число ассетов пресета
    /// здесь не проверяется.
    /// </remarks>
    public sealed partial class BannerSetPreset : ISelfCheck
    {
        /// <inheritdoc />
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            var seenKeys = new HashSet<string>(StringComparer.Ordinal);

            for (var i = 0; i < banners.Length; i++)
            {
                var entry = banners[i];
                var path = $"{nameof(banners)}[{i}]";

                if (!Banner.IsValidKey(entry.Key))
                    issues.Add(new SelfCheckIssue($"{path}.key", SelfCheckIssueKind.Error,
                        $"ключ «{entry.Key}» пуст или содержит «,»."));
                else if (!seenKeys.Add(entry.Key))
                    issues.Add(new SelfCheckIssue($"{path}.key", SelfCheckIssueKind.Error,
                        $"ключ «{entry.Key}» повторяется."));

                if (entry.Image == null)
                    issues.Add(new SelfCheckIssue($"{path}.image", SelfCheckIssueKind.Error,
                        "основная картинка не задана."));

                if (!Banner.IsValidLink(entry.Link))
                    issues.Add(new SelfCheckIssue($"{path}.link", SelfCheckIssueKind.Error,
                        $"ссылка «{entry.Link}» пуста или не абсолютный адрес http/https."));
            }

            issues.AddNested(nameof(imageReader), imageReader);
            return issues;
        }
    }
}
#endif
