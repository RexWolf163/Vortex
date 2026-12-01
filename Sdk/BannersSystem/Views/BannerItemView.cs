using UnityEngine;
using Vortex.Core.Extensions.DefaultEnums;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Sdk.BannersSystem.Controllers;
using Vortex.Sdk.BannersSystem.Model;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.PoolSystem;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.Sdk.BannersSystem.Views
{
    /// <summary>
    /// Баннер ротатора (на префабе элемента пула): основная картинка и картинка наведения, показ по текущему ключу
    /// ротатора, клик.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Части <see cref="UIComponent"/>: 0 — основная картинка, 1 — картинка наведения; переключатель —
    /// <c>On</c> у текущего баннера. Переключение частей при наведении — вёрстка.</item>
    /// <item>Нет данных пула на включении (элемент создан до связывания) — ничего не делает: законное состояние
    /// пула; пул включит элемент повторно уже с данными.</item>
    /// </list>
    /// </remarks>
    public sealed class BannerItemView : MonoBehaviour
    {
        [SerializeField, AutoLink, Tooltip("Элемент пула: источник данных баннера.")]
        private PoolItem item;

        [SerializeField, AutoLink, Tooltip("Компонент показа: части 0 — картинка, 1 — наведение.")]
        private UIComponent ui;

        private Banner _banner;
        private StringData _current;

        private void OnEnable()
        {
            _banner = item.GetData<Banner>();
            _current = item.GetData<StringData>();
            if (_banner == null)
                return;

            transform.localPosition = Vector3.zero;
            ui.SetSprite(_banner.Image, 0);
            ui.SetSprite(_banner.Hover, 1);
            ui.SetAction(OnClick);
            _current.OnUpdate += Refresh;
            Refresh(_current.Value);
        }

        private void OnDisable()
        {
            if (_current != null)
                _current.OnUpdate -= Refresh;
            _banner = null;
            _current = null;
        }

        private void Refresh(string key) =>
            ui.SetSwitcher(key == _banner.Key ? SwitcherState.On : SwitcherState.Off);

        private void OnClick() => BannerClickController.Click(_banner);
    }
}
