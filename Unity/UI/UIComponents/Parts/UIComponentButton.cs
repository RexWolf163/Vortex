using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Vortex.Unity.UI.Misc;

namespace Vortex.Unity.UI.UIComponents.Parts
{
    public class UIComponentButton : UIComponentPart
    {
        [SerializeField] private Button btn;
        [SerializeField] private AdvancedButton advBtn;

        /// <summary>
        /// Действие на клик ЛКМ (<see cref="Button"/> и <see cref="AdvancedButton"/>)
        /// </summary>
        private UnityAction _currentAction;

        /// <summary>
        /// Действие на клик ПКМ — только <see cref="AdvancedButton"/> (<see cref="AdvancedButton.OnAltClick"/>)
        /// </summary>
        private UnityAction _currentAltAction;

#if UNITY_EDITOR
        [OnInspectorInit]
        private void Search()
        {
            if (btn != null && advBtn != null)
                return;
            btn = GetComponent<Button>();
            advBtn = GetComponent<AdvancedButton>();
        }

        public override void SetDirty()
        {
            Dirty(btn);
            Dirty(advBtn);
        }
#endif
        /// <summary>
        /// Действие на клик ЛКМ; прежнее снимается. <c>null</c> — только снять
        /// </summary>
        public void PutData(UnityAction action) => PutData(action, ClickButton.Left);

        /// <summary>
        /// Действие на клик выбранной кнопкой указателя; прежнее действие этой кнопки снимается. <c>null</c> — только
        /// снять. ПКМ поддерживает только <see cref="AdvancedButton"/>: без него действие ПКМ не вешается (предупреждение
        /// в лог)
        /// </summary>
        public void PutData(UnityAction action, ClickButton button)
        {
            if (button == ClickButton.Right)
                PutAltData(action);
            else
                PutMainData(action);
        }

        private void PutAltData(UnityAction action)
        {
            if (_currentAltAction != null && advBtn != null)
                advBtn.RemoveOnClick(_currentAltAction, ClickButton.Right);

            _currentAltAction = action;
            if (action == null)
                return;
            if (advBtn != null)
                advBtn.AddOnClick(_currentAltAction, ClickButton.Right);
            else
                Debug.LogWarning($"[UIComponentButton: {name}] Клик ПКМ поддерживает только AdvancedButton — "
                                 + "действие не привязано", this);
        }

        private void PutMainData(UnityAction action)
        {
            if (_currentAction != null)
            {
                if (btn != null)
                    btn.onClick.RemoveListener(_currentAction);
                if (advBtn != null)
                    advBtn.RemoveOnClick(_currentAction);
            }

            _currentAction = action;
            if (action != null)
            {
                if (btn != null)
                    btn.onClick.AddListener(_currentAction);
                if (advBtn != null)
                    advBtn.AddOnClick(_currentAction);
            }
        }

        /// <summary>
        /// Программное нажатие кнопки части — ЛКМ. <see cref="AdvancedButton"/> — его <c>Press()</c> (визуал и логика
        /// нажатия по режиму фиксации клика). <see cref="Button"/> своего API нажатия не имеет — ему отправляется
        /// PointerDown (визуальное состояние «нажата»).
        /// </summary>
        public void CallPress() => CallPress(ClickButton.Left);

        /// <summary>
        /// Программное нажатие кнопки части выбранной кнопкой указателя. ЛКМ — как <see cref="CallPress()"/>; ПКМ —
        /// только у <see cref="AdvancedButton"/> (<c>Press(ClickButton.Right)</c>), <see cref="Button"/> ПКМ не знает
        /// </summary>
        public void CallPress(ClickButton button)
        {
            if (advBtn != null)
                advBtn.Press(button);
            if (btn != null && button == ClickButton.Left)
                ExecuteEvents.Execute(btn.gameObject, new PointerEventData(EventSystem.current),
                    ExecuteEvents.pointerDownHandler);
        }

        /// <summary>
        /// Программное отпускание кнопки части — ЛКМ. <see cref="AdvancedButton"/> — его <c>Release()</c> (клик по
        /// правилам режима фиксации; без предшествующего нажатия — ничего). <see cref="Button"/> — PointerUp и, если
        /// кнопка активна и интерактивна, <c>onClick</c>.
        /// </summary>
        public void CallRelease() => CallRelease(ClickButton.Left);

        /// <summary>
        /// Программное отпускание кнопки части выбранной кнопкой указателя. ЛКМ — как <see cref="CallRelease()"/>;
        /// ПКМ — только у <see cref="AdvancedButton"/> (<c>Release(ClickButton.Right)</c>)
        /// </summary>
        public void CallRelease(ClickButton button)
        {
            if (advBtn != null)
                advBtn.Release(button);
            if (btn != null && button == ClickButton.Left)
            {
                ExecuteEvents.Execute(btn.gameObject, new PointerEventData(EventSystem.current),
                    ExecuteEvents.pointerUpHandler);
                if (btn.IsActive() && btn.IsInteractable())
                    btn.onClick.Invoke();
            }
        }

        private void OnDestroy()
        {
            if (_currentAltAction != null && advBtn != null)
                advBtn.RemoveOnClick(_currentAltAction, ClickButton.Right);
            if (_currentAction == null)
                return;
            if (btn != null)
                btn.onClick.RemoveListener(_currentAction);
            if (advBtn != null)
                advBtn.RemoveOnClick(_currentAction);
        }
    }
}