using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.GallerySpritesSystem.Bus;
using Vortex.Sdk.GallerySpritesSystem.Controllers;
using Vortex.Sdk.GallerySpritesSystem.Models;
using Vortex.Unity.UI.TweenerSystem;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.Sdk.GallerySpritesSystem.View
{
    /// <summary>
    /// Просмотрщик арт-карточек пакета: пока включён, зарегистрирован в шине показа и принимает просьбы показать и скрыть
    /// карточку. Держит текущую карточку — последнюю принятую, в том числе ещё загружаемую; загружает и освобождает её
    /// картинку через контроллер пакета, выводит загруженную картинку в компонент интерфейса и открывает панель
    /// аниматором. Сбой загрузки сообщает в лог. Отдаёт текущую карточку дочерним виджетам панели.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Картинка и аниматор показа обязательны: без них просмотрщик пишет ошибку и не регистрируется. Компонент и аниматор
    /// держать на постоянно активном объекте, а открываемую панель — дочерней: выключение объекта просмотрщика снимает
    /// регистрацию, и просьбы показа теряются. Если одновременно включены два просмотрщика, второй отклоняется.
    /// </para>
    /// <para>
    /// Кнопка или жест закрытия вызывают <see cref="Close"/> — закрытие идёт через модель карточки и шину.
    /// </para>
    /// <para>
    /// Дочерние виджеты берут карточку через <see cref="GetData{T}"/> (<c>GallerySpriteCard</c>, <c>IGalleryCard</c>) и
    /// перечитывают её по <see cref="OnUpdateLink"/>. Им читать данные карточки, но не грузить и не освобождать её картинку.
    /// Обработчики <see cref="OnUpdateLink"/> не должны бросать и не должны повторять показ той же карточки из оповещения о
    /// сбое — при постоянном сбое это бесконечная рекурсия.
    /// </para>
    /// <para>
    /// При выключении показ закрывается и картинка освобождается; карточка об этом не оповещается.
    /// </para>
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class GallerySpriteCardViewer : MonoBehaviour, IGallerySpriteCardViewer, IDataStorage
    {
        private const string LogTag = "[GallerySpriteCardViewer]";

        [SerializeField, Tooltip("Компонент интерфейса, куда выводится полноэкранная картинка. Обязательный.")]
        private UIComponent fullscreen;

        [SerializeField, Tooltip("Аниматор показа: вперёд — открыть панель (после загрузки картинки), назад — закрыть. Обязательный.")]
        private TweenerHub showTweener;

        private GallerySpriteCard _current;
        private CancellationTokenSource _cts;
        private bool _registered;

        /// <summary>Текущая карточка сменилась — перечитать <see cref="GetData{T}"/>. Окончание загрузки не оповещается.</summary>
        public event Action OnUpdateLink;

        /// <summary>Текущая карточка (в том числе загружаемая) нужного типа или <c>null</c>.</summary>
        public T GetData<T>() where T : class => _current as T;

        /// <summary>Скрыть текущую карточку через её модель (кнопка или жест закрытия). Нет текущей — ничего не делает.</summary>
        public void Close()
        {
            var card = _current;
            if (card != null)
                card.Hide();
        }

        private void OnEnable()
        {
            if (fullscreen == null || showTweener == null)
            {
                Debug.LogError($"{LogTag} Не задана картинка или аниматор показа — просмотрщик не регистрируется.", this);
                return;
            }

            _registered = GallerySpriteCardBus.Register(this);
        }

        private void OnDisable()
        {
            if (_registered)
            {
                _registered = false;
                GallerySpriteCardBus.Unregister(this);
            }

            var card = _current;
            if (card == null)
                return;

            _current = null;
            CancelLoad();
            card.ReleaseFullscreen();
            showTweener.Back(true);
            OnUpdateLink?.Invoke();
        }

        /// <inheritdoc/>
        void IGallerySpriteCardViewer.Show(GallerySpriteCard card)
        {
            var previous = _current;
            if (ReferenceEquals(card, previous))
                return;

            _current = card;
            CancelLoad();
            // До запуска загрузки: у прямой ссылки и при попадании в кэш она завершается синхронно.
            var cts = new CancellationTokenSource();
            _cts = cts;

            if (previous != null)
            {
                previous.ReleaseFullscreen();
                showTweener.Back();
            }

            LoadAsync(card, cts).Forget();

            // При синхронном сбое загрузки оповещение уже отправил сбой.
            if (ReferenceEquals(_current, card))
                OnUpdateLink?.Invoke();
        }

        /// <inheritdoc/>
        void IGallerySpriteCardViewer.Hide(GallerySpriteCard card)
        {
            if (!ReferenceEquals(card, _current))
                return;

            _current = null;
            CancelLoad();
            card.ReleaseFullscreen();
            showTweener.Back();
            OnUpdateLink?.Invoke();
        }

        private async UniTaskVoid LoadAsync(GallerySpriteCard card, CancellationTokenSource cts)
        {
            var ct = cts.Token;
            Sprite sprite;
            try
            {
                sprite = await card.LoadFullscreenAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (Exception e)
            {
                Debug.LogError($"{LogTag} Картинка карточки «{card.Name}» не загружена — показ не " +
                               $"открыт.\n{e}", this);
                if (!ReferenceEquals(_cts, cts))
                    return;

                _current = null;
                _cts = null;
                cts.Dispose();
                OnUpdateLink?.Invoke();
                return;
            }

            if (!ReferenceEquals(_cts, cts))
            {
                // Устаревший результат: освобождать, только если карточка уже не текущая — указатель у неё один.
                if (!ReferenceEquals(card, _current))
                    card.ReleaseFullscreen();
                return;
            }

            _cts = null;
            cts.Dispose();
            fullscreen.SetSprite(sprite);
            showTweener.Forward();
        }

        private void CancelLoad()
        {
            var cts = _cts;
            if (cts == null)
                return;

            // Отвязать до Cancel: продолжения, запущенные синхронно внутри Cancel, видят запрос устаревшим.
            _cts = null;
            cts.Cancel();
            cts.Dispose();
        }
    }
}
