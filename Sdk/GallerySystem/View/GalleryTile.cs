using UnityEngine;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.System.Abstractions;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.TweenerSystem;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.Sdk.GallerySystem.View
{
    /// <summary>
    /// Плитка сетки галереи. Из хранилища элемента пула берёт превью, признак «закрыта», общий реактив выделения,
    /// карточку и уведомления (<see cref="GalleryTileCallbacks"/>); показывает превью и состояния «закрыта» и «выделена».
    /// По жестам вёрстки просит галерею выделить карточку (<see cref="Select"/>) и показывает карточку, если она не закрыта,
    /// сообщая галерее о показе (<see cref="Show"/>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Закрытую карточку плитка не показывает и галерею не уведомляет — даже если вёрстка пропустила клик. Это единственное
    /// место, где пакет держит запрет показа закрытой карточки: своя плитка проекта может его обойти.
    /// </para>
    /// <para>
    /// Перепривязка идёт при включении и при каждой смене данных элемента пула; состояния применяются без анимации, живая
    /// смена выделения — с анимацией. Неполные данные (плитка вне галереи, свежий элемент пула) — плитка пуста и ничего не
    /// делает. Признак «закрыта» за жизнь сетки не меняется.
    /// </para>
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class GalleryTile : MonoBehaviour
    {
        [SerializeField, ClassFilter(typeof(IDataStorage)), AutoLink,
         Tooltip("Хранилище данных плитки — обычно элемент пула.")]
        private MonoBehaviour storage;

        [SerializeField, Tooltip("Превью карточки. Необязательное.")]
        private UIComponent preview;

        [SerializeField, Tooltip("Анимация состояния «закрыта»: вперёд — закрыта. Необязательная.")]
        private TweenerHub closedTweener;

        [SerializeField, Tooltip("Анимация состояния «выделена»: вперёд — выделена. Необязательная.")]
        private TweenerHub selectedTweener;

        private IDataStorage _source;
        private IGalleryCard _card;
        private BoolData _closed;
        private StringData _selected;
        private GalleryTileCallbacks _callbacks;

        /// <summary>«Выделить»: просит галерею выделить карточку этой плитки. Без данных — ничего не делает.</summary>
        public void Select()
        {
            if (_callbacks == null)
                return;
            _callbacks.OnSelected();
        }

        /// <summary>
        /// «Показать»: показывает карточку и сообщает галерее о показе. Закрытая карточка или плитка без данных — ничего не
        /// делает.
        /// </summary>
        public void Show()
        {
            var card = _card;
            var closed = _closed;
            var callbacks = _callbacks;
            if (card == null || closed == null || callbacks == null || closed.Value)
                return;

            card.Show();
            callbacks.OnShown();
        }

        private void OnEnable()
        {
            _source ??= storage as IDataStorage;
            if (_source == null)
            {
                Debug.LogError($"[GalleryTile] '{name}': хранилище не реализует IDataStorage.", this);
                return;
            }

            _source.OnUpdateLink -= Relink;
            _source.OnUpdateLink += Relink;
            Relink();
        }

        private void OnDisable()
        {
            if (_source != null)
                _source.OnUpdateLink -= Relink;
            Unsubscribe();
        }

        private void Relink()
        {
            Unsubscribe();

            var sprite = _source.GetData<Sprite>();
            var card = _source.GetData<IGalleryCard>();
            var closed = _source.GetData<BoolData>();
            var selected = _source.GetData<StringData>();
            var callbacks = _source.GetData<GalleryTileCallbacks>();

            var complete = card != null && closed != null && selected != null && callbacks != null;
            if (preview != null)
            {
                Sprite shown = complete ? sprite : null;
                preview.SetSprite(shown);
            }

            if (!complete)
                return;

            _card = card;
            _closed = closed;
            _selected = selected;
            _callbacks = callbacks;

            ApplyClosed(true);
            ApplySelected(true);
            _selected.OnUpdateData += OnSelectedChanged;
        }

        private void Unsubscribe()
        {
            if (_selected != null)
                _selected.OnUpdateData -= OnSelectedChanged;

            _card = null;
            _closed = null;
            _selected = null;
            _callbacks = null;
        }

        private void OnSelectedChanged() => ApplySelected(false);

        private void ApplyClosed(bool skip)
        {
            if (closedTweener == null || _closed == null)
                return;

            if (_closed.Value) closedTweener.Forward(skip);
            else closedTweener.Back(skip);
        }

        private void ApplySelected(bool skip)
        {
            if (selectedTweener == null || _selected == null || _card == null)
                return;

            var cardName = _card.Name;
            if (!string.IsNullOrEmpty(cardName) && _selected.Value == cardName) selectedTweener.Forward(skip);
            else selectedTweener.Back(skip);
        }
    }
}
