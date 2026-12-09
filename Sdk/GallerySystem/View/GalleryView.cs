using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Sdk.GallerySystem.View.Config;
using Vortex.Sdk.RecordMarksSystem.Bus;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.PoolSystem;
using Vortex.Unity.UI.TweenerSystem;

namespace Vortex.Sdk.GallerySystem.View
{
    /// <summary>
    /// Галерея одной сцены. По своим настройкам при каждом включении, дождавшись готовности меток, собирает из карточек
    /// базы (<see cref="IGalleryCard"/>) сетку плиток: отбирает виды и исключённые карточки, определяет открытость по
    /// меткам или настройке сборки «вся галерея открыта», прячет закрытые или помечает их, упорядочивает, подменяет превью
    /// по настройке, показывает заглушку «пусто». Сообщает вёрстке о показанной карточке (<c>onCardShown</c>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Карточку везде определяет её имя (<see cref="IGalleryCard.Name"/>): по нему стоят метки, исключения и подмены
    /// превью. Имена карточек уникальны — это проверяет DataTests («Gallery»).
    /// </para>
    /// <para>
    /// Галерея только читает метки и не пишет их. Пока она включена, сетка не пересобирается: метка, поставленная в это
    /// время, и смена языка видны при следующем включении.
    /// </para>
    /// <para>
    /// Первая сборка идёт в <c>Start</c>, когда пул уже прошёл <c>Awake</c>; следующие — при каждом включении. Если
    /// система меток не готова, галерея ждёт её готовности — и в режиме «вся галерея открыта», где сами метки не
    /// читаются. Нет настроек меток или их хранилище не зарегистрировано —
    /// готовность не наступит, и галерея останется пустой (об этом пишет система меток). Готовность базы данных галерея
    /// не ждёт: включённая до загрузки базы, она покажет «пусто» до следующего включения.
    /// </para>
    /// <para>
    /// Показ закрытой карточки блокирует плитка пакета (<see cref="GalleryTile"/>); своя плитка проекта может эту
    /// блокировку обойти. Пул должен включаться и выключаться вместе с галереей (лучше — на одном объекте): элемент пула
    /// при выключении сам выходит из пула. В элементе пула лежит по одному объекту каждого типа: превью, признак
    /// «закрыта», карточка, уведомление плитки. Уведомление действительно, пока плитка привязана к элементу пула: после
    /// пересборки сетки и после выключения галереи прежнее уведомление вызывать нельзя.
    /// </para>
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed partial class GalleryView : MonoBehaviour
    {
        [SerializeField, ValueSelector("$GetAvailableMarks"),
         Tooltip("Метки открытия: карточка открыта, если на её имени стоит хотя бы одна из них. Пусто — все карточки " +
                 "закрыты (если галерея не открыта настройкой сборки).")]
        private string[] marks = new string[0];

        [SerializeField, ValueSelector("$GetCardTypes"),
         Tooltip("Разрешённые виды карточек (точный тип записи). Пусто — все виды.")]
        private string[] allowedTypes = new string[0];

        [SerializeField, ValueSelector("$GetCardTypes"),
         Tooltip("Запрещённые виды карточек (точный тип записи). Запрет сильнее разрешения.")]
        private string[] deniedTypes = new string[0];

        [SerializeField, ValueSelector("$GetCardNames"),
         Tooltip("Карточки (по имени записи), которые эта галерея не показывает.")]
        private string[] excludedCards = new string[0];

        [SerializeField, Tooltip("Закрытые карточки: не попадают в сетку или попадают с признаком «закрыта».")]
        private ClosedCardsMode closedCardsMode = ClosedCardsMode.Hide;

        [SerializeReference, Tooltip("Порядок сетки. Пусто — без сортировки, порядок базы (не гарантирован).")]
        private IGalleryCardComparer sorter;

        [SerializeField, Tooltip("Своё превью для конкретной карточки в этой галерее.")]
        private List<CardPreviewOverride> previewOverrides = new();

        [SerializeField, AutoLink, Tooltip("Пул плиток. Включается и выключается вместе с галереей.")]
        private Pool pool;

        [SerializeField, Tooltip("Необязательная анимация «пусто»: вперёд — сетка пуста, назад — есть карточки.")]
        private TweenerHub emptyStub;

        /// <summary>
        /// «Карточку показали» — точка расширения для вёрстки: имя показанной карточки. Вызывается после показа и может
        /// прийти при уже выключенной галерее (показ сам выключил окно); слушатели должны быть идемпотентны. По умолчанию
        /// ничего не делает. Переименование поля — только с <c>[FormerlySerializedAs]</c>, иначе привязки в префабах
        /// потеряются.
        /// </summary>
        [SerializeField,
         Tooltip("Карточку показали (имя карточки). Вызывается после показа, в том числе если показ выключил галерею; " +
                 "слушатели должны быть идемпотентны. По умолчанию ничего не делает.")]
        private UnityEvent<string> onCardShown = new();

        /// <summary>Владелец признаков «закрыта»: писать их может только код этого класса.</summary>
        private static readonly object OwnerKey = new();

        private bool _started;
        private bool _built;

        private void Start()
        {
            _started = true;
            if (isActiveAndEnabled)
                TryBuild();
        }

        private void OnEnable()
        {
            if (_started)
                TryBuild();
        }

        private void OnDisable()
        {
            RecordMarksBus.OnReady -= OnMarksReady;
            if (pool != null)
                pool.Clear();
            _built = false;
        }

        private void TryBuild()
        {
            if (_built)
                return;

            if (pool == null)
            {
                Debug.LogError($"[GalleryView] '{name}': пул плиток не задан.", this);
                return;
            }

            if (!RecordMarksBus.IsReady)
            {
                RecordMarksBus.OnReady -= OnMarksReady;
                RecordMarksBus.OnReady += OnMarksReady;
                return;
            }

            Build();
        }

        /// <summary>
        /// Готовность меток. Сборка идёт внутри одноразовой рассылки шины, поэтому её исключение пишется в лог и не уходит
        /// в рассылку — иначе другие подписчики не получат готовность. Сетка после сбоя пуста или неполна до следующего
        /// включения.
        /// </summary>
        private void OnMarksReady()
        {
            RecordMarksBus.OnReady -= OnMarksReady;
            if (!isActiveAndEnabled)
                return;

            try
            {
                TryBuild();
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }
        }

        /// <summary>
        /// Сборка сетки. Сначала список считается целиком без записи в поля (сбой здесь, в том числе сортировщика, не
        /// меняет состояние), затем записывается признак сборки, ставится заглушка и наполняется пул. Порядок шагов не
        /// менять: на нём держатся повторный вход и описание сбоев.
        /// </summary>
        private void Build()
        {
            var cards = CollectCards();
            if (sorter != null)
                cards.Sort((a, b) => sorter.Compare(a.card, b.card));

            _built = true;
            ApplyEmptyStub(cards.Count == 0);
            FillPool(cards);
        }

        /// <summary>
        /// Карточки сетки без порядка: виды (запрет сильнее разрешения), исключённые, открытость по меткам или настройке
        /// сборки, режим закрытых. Поля виджета не меняет.
        /// </summary>
        private List<(IGalleryCard card, bool open)> CollectCards()
        {
            var allCardsOpen = ReadAllCardsOpen();
            var marked = allCardsOpen ? null : CollectMarked();

            var allowed = allowedTypes.Length > 0 ? new HashSet<string>(allowedTypes) : null;
            var denied = deniedTypes.Length > 0 ? new HashSet<string>(deniedTypes) : null;
            var excluded = excludedCards.Length > 0 ? new HashSet<string>(excludedCards) : null;

            var records = Database.GetRecords(typeof(IGalleryCard));
            var cards = new List<(IGalleryCard card, bool open)>(records.Length);
            foreach (var record in records)
            {
                var typeName = record.GetType().FullName;
                if (allowed != null && !allowed.Contains(typeName)) continue;
                if (denied != null && denied.Contains(typeName)) continue;

                var card = (IGalleryCard)record;
                if (excluded != null && excluded.Contains(card.Name)) continue;

                var open = allCardsOpen || marked.Contains(card.Name);
                if (!open && closedCardsMode == ClosedCardsMode.Hide) continue;

                cards.Add((card, open));
            }

            return cards;
        }

        /// <summary>Заглушка «пусто» без анимации: сборка — момент открытия галереи.</summary>
        private void ApplyEmptyStub(bool empty)
        {
            if (emptyStub == null)
                return;

            if (empty) emptyStub.Forward(true);
            else emptyStub.Back(true);
        }

        /// <summary>Пул заново: по элементу на карточку — превью (с подменой), «закрыта», карточка, уведомление.</summary>
        private void FillPool(List<(IGalleryCard card, bool open)> cards)
        {
            var previews = CollectPreviewOverrides();

            pool.Clear();
            foreach (var (card, open) in cards)
            {
                var cardName = card.Name;
                var preview = previews.TryGetValue(cardName, out var overridden) ? overridden : card.Icon;
                var callbacks = new GalleryTileCallbacks(() => OnTileShown(cardName));
                pool.AddItem(new object[] { preview, new BoolData(!open, OwnerKey), card, callbacks });
            }
        }

        /// <summary>
        /// Режим «вся галерея открыта» из настройки сборки. Ассета нет — предупреждение и обычная работа по меткам.
        /// </summary>
        private bool ReadAllCardsOpen()
        {
            var settings = Resources.Load<GallerySettings>(GallerySettings.ResourcePath);
            if (settings != null)
                return settings.AllCardsOpen;

            Debug.LogWarning($"[GalleryView] '{name}': настройка сборки не найдена в Resources/" +
                             $"{GallerySettings.ResourcePath} — галерея работает по меткам.", this);
            return false;
        }

        /// <summary>
        /// Имена карточек, помеченные хотя бы одной из выбранных меток. Пустой список меток — пустой набор.
        /// </summary>
        private HashSet<string> CollectMarked()
        {
            var result = new HashSet<string>();
            foreach (var mark in marks)
                result.UnionWith(RecordMarksBus.GetMarked(mark));
            return result;
        }

        /// <summary>
        /// Подмены превью по именам карточек: пустое имя или пустая картинка — подмены нет; при повторе карточки действует
        /// первая.
        /// </summary>
        private Dictionary<string, Sprite> CollectPreviewOverrides()
        {
            var result = new Dictionary<string, Sprite>();
            foreach (var entry in previewOverrides)
            {
                if (entry == null || string.IsNullOrEmpty(entry.CardName) || entry.Preview == null)
                    continue;
                result.TryAdd(entry.CardName, entry.Preview);
            }

            return result;
        }

        private void OnTileShown(string cardName) => onCardShown.Invoke(cardName);
    }
}
