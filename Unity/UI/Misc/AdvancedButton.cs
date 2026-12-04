using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.Unity.UI.Misc
{
    /// <summary>
    /// Класс "доработанной" кнопки.
    /// Транслирует события Нажал, Отпустил, Вошел в границы и вышел за границы.
    /// <list type="bullet">
    /// <item>Фильтр кнопки указателя: принимаются только ЛКМ и ПКМ (<see cref="ClickButton"/>), и из них — отмеченные в
    /// поле <c>buttons</c> (<see cref="ClickButtonMask"/>, по умолчанию обе; <see cref="Accepts"/>); события остальных
    /// кнопок (СКМ и т.п., неотмеченные) игнорируются — ни визуала, ни клика. Кнопка определяется по
    /// <see cref="PointerEventData.button"/>, поэтому так же разделяются сигналы виртуального курсора (его UGUI-модуль
    /// отдаёт BaseClick как Left, ContextClick как Right).</item>
    /// <item>Клик ЛКМ — <see cref="OnClick"/> (и <c>onClick</c> инспектора), клик ПКМ — <see cref="OnAltClick"/>.
    /// Режим фиксации клика (<see cref="ClickRegType"/>) общий для обеих кнопок.</item>
    /// <item>Нажатие отслеживается по каждой кнопке отдельно; визуал Pressed — пока зажата хотя бы одна.
    /// <see cref="OnPressed"/> / <see cref="OnReleased"/> — нажатие и отпускание любой принимаемой кнопки.</item>
    /// <item>Программное нажатие (<see cref="Press()"/> / <see cref="Release()"/>) — ЛКМ; перегрузки с
    /// <see cref="ClickButton"/> — выбранной кнопкой.</item>
    /// </list>
    /// </summary>
    public class AdvancedButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler,
        IPointerUpHandler, IPointerClickHandler
    {
        /// <summary>
        /// Максимальная длительность нажатия (мс), при которой release ещё считается частью
        /// клика в режиме <see cref="ClickRegType.OnClick"/>. Дольше — считается «удержанием»,
        /// клик не регистрируется. Дистанционный фильтр (drag) выполняется самим EventSystem
        /// через <see cref="EventSystems.EventSystem.pixelDragThreshold"/> — настраивается
        /// в EventSystem-компоненте сцены.
        /// </summary>
        private const float TimeForClickMs = 200f;

        /// <summary>
        /// Число принимаемых кнопок — по <see cref="ClickButton"/>
        /// </summary>
        private static readonly int ButtonCount = Enum.GetValues(typeof(ClickButton)).Length;

        /// <summary>
        /// Способ фиксации кликов
        /// </summary>
        private enum ClickRegType
        {
            OnTap,
            OnUpInBorders,
            OnUpAnywhere,
            OnClick, // Нажата и отпущена быстрее чем за TimeForClickMs, и EventSystem не классифицировала жест как drag
        }

        private enum ButtonVisualState
        {
            Free,
            Hover,
            Pressed
        }

        /// <summary>
        /// Клик ЛКМ зарегистрирован согласно выбранной схеме
        /// </summary>
        public event Action OnClick;

        /// <summary>
        /// Клик ПКМ зарегистрирован согласно выбранной схеме
        /// </summary>
        public event Action OnAltClick;

        /// <summary>
        /// Нажатие на кнопку (любой принимаемой кнопкой указателя)
        /// </summary>
        public event Action OnPressed;

        /// <summary>
        /// Кнопка отпущена (любая принимаемая кнопка указателя)
        /// </summary>
        public event Action OnReleased;

        /// <summary>
        /// Курсор над кнопкой
        /// </summary>
        public event Action OnHover;

        /// <summary>
        /// курсор покинул кнопку
        /// </summary>
        public event Action OnExit;

        /// <summary>
        /// Клик ЛКМ
        /// </summary>
        [SerializeField] private UnityEvent[] onClick;

        [SerializeField] private UnityEvent[] onHover;
        [SerializeField] private UnityEvent[] onExit;

        [SerializeField] private ClickRegType clickRegType = ClickRegType.OnClick;

        /// <summary>
        /// Кнопки указателя, которые учитывает кнопка (по умолчанию обе). Неучтённая кнопка игнорируется целиком: ни
        /// визуала, ни клика, ни <see cref="OnPressed"/>/<see cref="OnReleased"/>; программное нажатие ею
        /// (<see cref="Press(ClickButton)"/>) — тоже ничего; привязка действия к ней
        /// (<see cref="AddOnClick(UnityAction, ClickButton)"/>) — предупреждение в лог
        /// </summary>
        [SerializeField, EnumToggleButtons]
        private ClickButtonMask buttons = ClickButtonMask.Left | ClickButtonMask.Right;

        [SerializeField, StateSwitcher(typeof(ButtonVisualState))]
        private UIStateSwitcher uiStateSwitcher;

        /// <summary>
        /// Зажатые кнопки (индекс — <see cref="ClickButton"/>)
        /// </summary>
        private readonly bool[] _pressed = new bool[ButtonCount];

        private bool _inBorders = false;

        /// <summary>
        /// Время нажатия по кнопкам (индекс — <see cref="ClickButton"/>)
        /// </summary>
        private readonly DateTime[] _clickTime = new DateTime[ButtonCount];

        /// <summary>
        /// Зажата хотя бы одна кнопка
        /// </summary>
        private bool AnyPressed
        {
            get
            {
                foreach (var pressed in _pressed)
                    if (pressed)
                        return true;
                return false;
            }
        }

        private void OnEnable()
        {
            Array.Clear(_pressed, 0, _pressed.Length);
            uiStateSwitcher?.ResetStates();
            Set(ButtonVisualState.Free);
        }

        private void OnDisable()
        {
            _inBorders = false;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _inBorders = true;
            foreach (var act in onHover)
                act?.Invoke();

            // B-2: если палец/курсор всё ещё прижат, возвращаем визуал в Pressed,
            // а не сбрасываем в Hover. Сценарий: нажали → увели за пределы → вернули обратно.
            Set(AnyPressed ? ButtonVisualState.Pressed : ButtonVisualState.Hover);

            OnHover?.Invoke();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _inBorders = false;
            foreach (var act in onExit)
                act?.Invoke();
            if (!AnyPressed)
                Set(ButtonVisualState.Free);

            OnExit?.Invoke();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (TryGetButton(eventData, out var button))
                Down(button);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (TryGetButton(eventData, out var button))
                Up(button, false);
        }

        /// <summary>
        /// Канонический сигнал «это был клик, а не drag» от UGUI EventSystem.
        /// Гарантии Unity:
        ///   • OnPointerDown был на этом же объекте;
        ///   • OnPointerUp произошёл, пока указатель находился над этим объектом;
        ///   • в цикле жеста никто не получил OnBeginDrag (ни эта кнопка, ни родители),
        ///     то есть смещение не превысило <see cref="EventSystems.EventSystem.pixelDragThreshold"/>;
        ///   • eventData.eligibleForClick === true.
        /// Если кнопка лежит в <c>ScrollRect</c>, при скролле родитель получит drag, и
        /// этот метод не будет вызван вовсе — клик корректно подавится без дополнительных
        /// флагов.
        /// </summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (!TryGetButton(eventData, out var button))
                return;

            if (clickRegType == ClickRegType.OnUpInBorders)
            {
                Click(button);
                return;
            }

            if (clickRegType == ClickRegType.OnClick && IsQuick(button))
                Click(button);
        }

        /// <summary>
        /// Нажатие кнопкой указателя: визуал Pressed, в режиме OnTap — клик
        /// </summary>
        private void Down(ClickButton button)
        {
            _pressed[(int)button] = true;
            if (clickRegType == ClickRegType.OnTap)
                Click(button);

            Set(ButtonVisualState.Pressed);

            _clickTime[(int)button] = DateTime.Now;

            OnPressed?.Invoke();
        }

        /// <summary>
        /// Отпускание кнопки указателя
        /// </summary>
        /// <param name="button">Кнопка указателя</param>
        /// <param name="external">Программное отпускание (<see cref="Release()"/>): UGUI не вызовет
        /// <see cref="OnPointerClick"/>, клик режимов OnClick/OnUpInBorders фиксируется здесь</param>
        private void Up(ClickButton button, bool external)
        {
            _pressed[(int)button] = false;

            // OnUpAnywhere: контракт режима — release фиксируется где угодно, даже если
            // EventSystem классифицировала жест как drag. Если такое поведение нежелательно
            // (типичный кейс — кнопка внутри ScrollRect), используй ClickRegType.OnClick
            // или ClickRegType.OnUpInBorders: они идут через IPointerClickHandler и
            // автоматически отсеивают drag.
            if (clickRegType == ClickRegType.OnUpAnywhere)
                Click(button);

            // Внешний программный клик через Press()/Release(). EventSystem
            // IPointerClickHandler в этом случае не вызовет (это не пользовательский input),
            // поэтому режим OnClick/OnUpInBorders требует ручной обработки — по правилам
            // своего режима: OnUpInBorders — без ограничения времени (внешнее нажатие
            // всегда «в границах»), OnClick — с проверкой времени (смещение нулевое).
            if (external
                && (clickRegType == ClickRegType.OnUpInBorders
                    || clickRegType == ClickRegType.OnClick && IsQuick(button)))
                Click(button);

            Set(AnyPressed
                ? ButtonVisualState.Pressed
                : _inBorders
                    ? ButtonVisualState.Hover
                    : ButtonVisualState.Free);

            OnReleased?.Invoke();
        }

        /// <summary>
        /// Нажатие кнопки длилось меньше <see cref="TimeForClickMs"/>
        /// </summary>
        private bool IsQuick(ClickButton button) =>
            (DateTime.Now - _clickTime[(int)button]).TotalMilliseconds < TimeForClickMs;

        /// <summary>
        /// Кнопка учитывает эту кнопку указателя (фильтр <see cref="buttons"/>)
        /// </summary>
        public bool Accepts(ClickButton button) => (buttons & (ClickButtonMask)(1 << (int)button)) != 0;

        /// <summary>
        /// Фильтр кнопки указателя: ЛКМ и ПКМ, отмеченные в <see cref="buttons"/>, принимаются; остальные — нет
        /// </summary>
        private bool TryGetButton(PointerEventData eventData, out ClickButton button)
        {
            switch (eventData.button)
            {
                case PointerEventData.InputButton.Left:
                    button = ClickButton.Left;
                    break;
                case PointerEventData.InputButton.Right:
                    button = ClickButton.Right;
                    break;
                default:
                    button = default;
                    return false;
            }

            return Accepts(button);
        }

        private void Click(ClickButton button)
        {
            switch (button)
            {
                case ClickButton.Left:
                    foreach (var act in onClick)
                        act?.Invoke();
                    OnClick?.Invoke();
                    break;
                case ClickButton.Right:
                    OnAltClick?.Invoke();
                    break;
            }
        }

        private void Set(ButtonVisualState state) => uiStateSwitcher?.Set(state);

        /// <summary>
        /// Внешнее управление нажатием — ЛКМ
        /// </summary>
        public void Press() => Press(ClickButton.Left);

        /// <summary>
        /// Внешнее управление нажатием выбранной кнопкой указателя; кнопка не учитывается фильтром — ничего
        /// </summary>
        public void Press(ClickButton button)
        {
            if (Accepts(button))
                Down(button);
        }

        /// <summary>
        /// Внешнее управление отпусканием — ЛКМ
        /// </summary>
        public void Release() => Release(ClickButton.Left);

        /// <summary>
        /// Внешнее управление отпусканием выбранной кнопки указателя; кнопка не зажата — ничего
        /// </summary>
        public void Release(ClickButton button)
        {
            if (!_pressed[(int)button])
                return;
            Up(button, true);
        }

        private Dictionary<(UnityAction, ClickButton), Action> _wrappedActions;

        /// <summary>
        /// Подписать действие на клик ЛКМ
        /// </summary>
        public void AddOnClick(UnityAction currentAction) => AddOnClick(currentAction, ClickButton.Left);

        /// <summary>
        /// Подписать действие на клик выбранной кнопкой указателя: ЛКМ — <see cref="OnClick"/>, ПКМ —
        /// <see cref="OnAltClick"/>. Повторная подписка того же действия на ту же кнопку — ничего. Кнопка указателя не
        /// учитывается фильтром (<see cref="Accepts"/>) — действие подписывается, но предупреждение в лог: оно не
        /// сработает, пока кнопку не отметят в фильтре
        /// </summary>
        public void AddOnClick(UnityAction currentAction, ClickButton button)
        {
            if (!Accepts(button))
                Debug.LogWarning($"[AdvancedButton: {name}] Действие привязано к кнопке указателя {button}, но она не " +
                                 "отмечена в фильтре кнопок — действие не сработает", this);

            _wrappedActions ??= new Dictionary<(UnityAction, ClickButton), Action>();
            // B-3: защита от двойной подписки одного UnityAction. Без неё повторный
            // AddOnClick перезаписывал словарь новым wrapper'ом, а старый wrapper
            // оставался подписан на OnClick — RemoveOnClick его уже не находил.
            var key = (currentAction, button);
            if (_wrappedActions.ContainsKey(key)) return;
            Action wrapper = currentAction.Invoke;
            _wrappedActions[key] = wrapper;
            if (button == ClickButton.Right)
                OnAltClick += wrapper;
            else
                OnClick += wrapper;
        }

        /// <summary>
        /// Снять действие с клика ЛКМ
        /// </summary>
        public void RemoveOnClick(UnityAction currentAction) => RemoveOnClick(currentAction, ClickButton.Left);

        /// <summary>
        /// Снять действие с клика выбранной кнопкой указателя
        /// </summary>
        public void RemoveOnClick(UnityAction currentAction, ClickButton button)
        {
            if (_wrappedActions == null || !_wrappedActions.Remove((currentAction, button), out var wrapper)) return;
            if (button == ClickButton.Right)
                OnAltClick -= wrapper;
            else
                OnClick -= wrapper;
        }
    }
}
