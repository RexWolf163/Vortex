using System;
using UnityEngine;
using Vortex.Core.Extensions.DefaultEnums;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Sdk.BannersSystem.Model;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.PoolSystem;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.Sdk.BannersSystem.Views
{
    /// <summary>
    /// Точка выбора баннера ротатора (на префабе элемента пула): активна у текущего баннера, нажатие выбирает баннер.
    /// </summary>
    /// <remarks>
    /// Нажатие на точку не поднимает событие клика по баннеру (ТЗ 1.5). Нет данных пула на включении — ничего
    /// не делает (законное состояние пула).
    /// </remarks>
    public sealed class BannerDotView : MonoBehaviour
    {
        [SerializeField, AutoLink, Tooltip("Элемент пула: источник данных точки.")]
        private PoolItem item;

        [SerializeField, AutoLink, Tooltip("Компонент точки: переключатель On — текущий баннер; действие — выбор.")]
        private UIComponent ui;

        private string _key;
        private StringData _current;
        private Action<string> _select;

        private void OnEnable()
        {
            var banner = item.GetData<Banner>();
            if (banner == null)
                return;

            _key = banner.Key;
            _current = item.GetData<StringData>();
            _select = item.GetData<Action<string>>();
            ui.SetAction(OnPress);
            _current.OnUpdate += Refresh;
            Refresh(_current.Value);
        }

        private void OnDisable()
        {
            if (_current != null)
                _current.OnUpdate -= Refresh;
            _key = null;
            _current = null;
            _select = null;
        }

        private void Refresh(string key) =>
            ui.SetSwitcher(key == _key ? SwitcherState.On : SwitcherState.Off);

        private void OnPress() => _select(_key);
    }
}
