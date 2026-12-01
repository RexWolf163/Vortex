using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Sdk.BannersSystem.Bus;
using Vortex.Sdk.BannersSystem.Controllers;
using Vortex.Sdk.BannersSystem.Model;
using Vortex.Unity.UI.UIComponents;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using System;
using Vortex.Sdk.BannersSystem.Editor;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Sdk.BannersSystem.Views
{
    /// <summary>
    /// Одиночный баннер по ключу пресета: снимок на включении, показ, клик.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Ключ ищется в годной записи; иначе — по настройке: скрыться или показать баннер пресета. Ключа нет
    /// и в пресете — скрыться, ошибка в лог (ТЗ 2.4).</item>
    /// <item>Режим слияния не применяется: при «замене по ключу без новых» вьюшка может показать баннер, которого
    /// нет в наборе ротатора.</item>
    /// <item>Части <see cref="UIComponent"/>: 0 — картинка, 1 — наведение.</item>
    /// </list>
    /// </remarks>
    public sealed class BannerSingleView : MonoBehaviour
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        [SerializeField, Tooltip("Компонент показа: части 0 — картинка, 1 — наведение.")]
        private UIComponent ui;

        [SerializeField, Tooltip("Корень показа: скрыт, когда баннера нет.")]
        private GameObject content;

        [SerializeField, ValueDropdown("PresetKeys"), Tooltip("Ключ баннера из пресета.")]
        private string key;

        [SerializeField, Tooltip("Что показать, если годная запись не даёт баннер ключа.")]
        private BannerFallbackMode fallback;

        private readonly List<Object> _owned = new();
        private Banner _banner;

        private void OnEnable()
        {
            if (!BannersBus.TryBuildSingle(key, fallback, _owned, out _banner))
            {
                content.SetActive(false);
                return;
            }

            content.SetActive(true);
            ui.SetSprite(_banner.Image, 0);
            ui.SetSprite(_banner.Hover, 1);
            ui.SetAction(OnClick);
        }

        private void OnDisable()
        {
            content.SetActive(false);
            BannersBus.Release(_owned);
            _banner = null;
        }

        private void OnClick() => BannerClickController.Click(_banner);

#if UNITY_EDITOR
        private IEnumerable<string> PresetKeys() => BannerSetPresetFinder.Keys();

        /// <summary>Самопроверка: ключ есть в пресете (ТЗ 1.7); пресета нет — проверить не по чему.</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            if (BannerSetPresetFinder.ActivePaths().Count == 0)
            {
                issues.Add(new SelfCheckIssue(nameof(key), SelfCheckIssueKind.NoContext,
                    "пресет баннеров не найден — ключ проверить не по чему."));
                return issues;
            }

            foreach (var presetKey in BannerSetPresetFinder.Keys())
                if (string.Equals(presetKey, key, StringComparison.Ordinal))
                    return issues;

            issues.Add(new SelfCheckIssue(nameof(key), SelfCheckIssueKind.Error, $"ключа «{key}» нет в пресете баннеров."));
            return issues;
        }
#endif
    }
}
