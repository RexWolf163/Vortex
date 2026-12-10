using System.Collections.Generic;
using UnityEngine;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.Unity.UI.CarouselSystem
{
    /// <summary>
    /// Кнопки переключения карусели: на каждый элемент карусели — экземпляр образца кнопки в контейнере.
    /// Текст кнопки — ключ элемента, подставленный в паттерн <c>textPattern</c> вместо <c>{0}</c>
    /// (<see cref="UIComponent.SetText(string)"/>, с локализацией по настройке компонента). Иконка элемента
    /// (<see cref="UICarousel.GetIcon"/>), если задана, уходит во все слоты графики кнопки.
    /// Действие — <see cref="UICarousel.ScrollTo"/> к этому ключу. Свитчер кнопки (позиция 0) получает номер <c>selectedState</c>, если её ключ — текущий ключ карусели, иначе — <c>unselectedState</c>.
    /// </summary>
    /// <remarks>
    /// Кнопки строятся один раз, когда карусель уже построена: на <c>Start</c> или, если карусель тогда ещё не была
    /// построена, на ближайшем <c>OnEnable</c>. Состав элементов карусели после построения не меняется — пересборки
    /// нет. Порядок кнопок — порядок элементов на полосе (<see cref="UICarousel.Keys"/>), они добавляются в конец
    /// контейнера; существующих детей контейнера вьюшка не трогает.
    /// Подписка на <see cref="UICarousel.CurrentKey"/> — пока вьюшка включена; при включении свитчеры выставляются
    /// по текущему ключу.
    /// </remarks>
    public sealed class CarouselButtonsView : MonoBehaviour
    {
        [SerializeField, Tooltip("Карусель, элементы которой переключают кнопки.")]
        private UICarousel carousel;

        [SerializeField, Tooltip("Контейнер кнопок.")]
        private RectTransform container;

        [SerializeField, Tooltip("Образец кнопки: текст — ключ элемента, действие (позиция 0) — переход к элементу, " +
                                 "свитчер (позиция 0) — выбранность.")]
        private UIComponent buttonPrefab;

        [SerializeField,
         Tooltip("Паттерн текста кнопки: {0} заменяется ключом элемента. Например, UIHub.Navigation.{0}.Btn. " +
                 "Пусто — ключ как есть.")]
        private string textPattern = "{0}";

        [SerializeField, Tooltip("Номер состояния свитчера кнопки выбранного элемента карусели."), Min(0)]
        private int selectedState = 1;

        [SerializeField, Tooltip("Номер состояния свитчера кнопки невыбранного элемента карусели."), Min(0)]
        private int unselectedState;

        /// <summary>Построенные кнопки и ключи их элементов</summary>
        private readonly List<(string key, UIComponent button)> _buttons = new();

        /// <summary>Прошёл ли Start: до него карусель могла ещё не построиться</summary>
        private bool _started;

        /// <summary>Кнопки построены (или построение отменено ошибкой настройки)</summary>
        private bool _filled;

        /// <summary>Подписана ли вьюшка на текущий ключ карусели</summary>
        private bool _subscribed;

        private void Start()
        {
            _started = true;
            TryFill();
            Subscribe();
        }

        private void OnEnable()
        {
            if (!_started)
                return;
            TryFill();
            Subscribe();
        }

        private void OnDisable()
        {
            if (!_subscribed)
                return;
            carousel.CurrentKey.OnUpdate -= Refresh;
            _subscribed = false;
        }

        private void TryFill()
        {
            if (_filled)
                return;

            if (carousel == null || container == null || buttonPrefab == null)
            {
                Debug.LogError($"[CarouselButtonsView] {name}: carousel, container or button prefab is not set", this);
                _filled = true;
                return;
            }

            if (!carousel.IsBuilt)
                return;

            _filled = true;
            var pattern = string.IsNullOrEmpty(textPattern) ? "{0}" : textPattern;
            if (!pattern.Contains("{0}"))
                Debug.LogWarning($"[CarouselButtonsView] {name}: text pattern '{pattern}' has no {{0}} — " +
                                 "all buttons get the same text", this);

            foreach (var key in carousel.Keys)
            {
                var button = Instantiate(buttonPrefab, container, false);
                button.name = $"{buttonPrefab.name} [{key}]";
                button.SetText(pattern.Replace("{0}", key));

                // На все слоты графики образца; слотов нет — ничего. Иконка не задана — графика образца остаётся
                var icon = carousel.GetIcon(key);
                if (icon != null)
                    button.SetSprite(icon);
                button.SetAction(() => carousel.ScrollTo(key));
                _buttons.Add((key, button));
            }
        }

        /// <summary>Подписка на текущий ключ и выставление свитчеров — только когда кнопки построены</summary>
        private void Subscribe()
        {
            if (_subscribed || _buttons.Count == 0)
                return;
            carousel.CurrentKey.OnUpdate += Refresh;
            _subscribed = true;
            Refresh(carousel.CurrentKey.Value);
        }

        private void Refresh(string currentKey)
        {
            foreach (var (key, button) in _buttons)
                button.SetSwitcher(key == currentKey ? selectedState : unselectedState, 0);
        }
    }
}
