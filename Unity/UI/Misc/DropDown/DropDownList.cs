using System;
using UnityEngine;
using UnityEngine.UI;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.PoolSystem;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.Unity.UI.Misc.DropDown
{
    public class DropDownList : MonoBehaviour
    {
        [SerializeField] private Pool pool;

        [SerializeField] private ScrollRect scrollRect;

        [SerializeField, StateSwitcher(typeof(DropDownDirection))]
        private UIStateSwitcher directionSwitcher;

        private DropDownListModel _model;

        private string _listHash;

        private bool _scrollPending;

        public void Set(string[] text, Action<int> select, Action closeList, int selectedIndex = 0,
            bool closeOnSelected = false, int scrollSensitivity = 1,
            DropDownDirection direction = DropDownDirection.RightDown)
        {
            if (text == null || text.Length == 0)
            {
                Debug.LogError("[DropDownList] Call on empty list.", this);
                Destroy(gameObject);
                return;
            }

            directionSwitcher?.Set(direction); // вид вывода — на каждый вызов

            var newHash = string.Join(";", text);
            if (newHash.Equals(_listHash))
            {
                _model.Current = selectedIndex;
                ScrollToCurrent(); // фикс: сброс скролла и на совпавшем хэше, не полагаясь на SetActive→OnEnable
                return;
            }

            _model?.Dispose();
            _model = new DropDownListModel(select, closeList, text, closeOnSelected, selectedIndex)
            {
                ScrollSensitivity = scrollSensitivity
            };
            _listHash = newHash;

            Rebuild();
        }

        private void OnEnable() => Rebuild();

        private void Rebuild()
        {
            if (_model == null)
                return;

            pool.Clear();
            var l = _model.Texts.Count;
            for (var i = 0; i < l; i++)
                pool.AddItem(_model, new IntData(i));

            if (scrollRect == null)
                return;

            scrollRect.scrollSensitivity = _model.ScrollSensitivity;
            ScrollToCurrent();
        }

        /// <summary>
        /// Прокрутка к текущему пункту откладывается до LateUpdate: в момент вызова пункты пула только
        /// созданы (а при открытии ещё и не все OnEnable отработали), лейаут контента не перестроен,
        /// и ScrollRect считает границы по старому размеру — двигается скроллбар, но не сам перечень.
        /// </summary>
        private void ScrollToCurrent() => _scrollPending = true;

        private void LateUpdate()
        {
            if (!_scrollPending)
                return;

            _scrollPending = false;
            ApplyScrollToCurrent();
        }

        private void ApplyScrollToCurrent()
        {
            if (scrollRect == null || _model == null)
                return;

            if (scrollRect.content != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);

            var l = _model.Texts.Count;
            var v = l <= 1 ? 0f : (float)_model.Current / (l - 1); // фикс: l == 1 → без деления на ноль
            scrollRect.normalizedPosition =
                new Vector2(scrollRect.horizontal ? 1 - v : 0, scrollRect.vertical ? 1 - v : 0);
        }

        public void CloseList() => _model.CloseCallback?.Invoke();
    }
}