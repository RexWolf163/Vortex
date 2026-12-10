using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.EventSystems;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Unity.UI.Misc;
using Vortex.Unity.UI.TweenerSystem.UniTaskTweener;

namespace Vortex.Unity.UI.CarouselSystem
{
    /// <summary>
    /// Карусель префабов разного размера: строит экземпляры из списка, раскладывает их вдоль оси, прокручивает
    /// к ключу или к соседу (<see cref="ScrollTo"/>, <see cref="Next"/>, <see cref="Prev"/>) и свайпом, транслирует
    /// каждому экземпляру сигналы удалённости, смещения и фокуса в <see cref="DataStorage"/> на его корне.
    /// </summary>
    /// <remarks>
    /// Контракт вёрстки: <c>content</c> — отдельный контейнер только под элементы, без <c>LayoutGroup</c>; корень
    /// префаба элемента — <c>RectTransform</c> фиксированного размера (не растянут по оси прокрутки, без
    /// layout-компонентов), масштаб 1, без поворота, с <see cref="DataStorage"/> только под сигналы карусели; размер
    /// карусели не задаётся layout-компонентами. Для свайпа в промежутках между элементами на корне карусели нужен
    /// raycast-<c>Graphic</c> (например, прозрачный <c>Image</c>).
    /// Настройки раскладки снимаются при построении (<c>Awake</c>); размер карусели — тоже: при смене разрешения
    /// клоны не досоздаются. Прокрутка идёт на масштабированном времени: при <c>Time.timeScale = 0</c> стоит.
    /// </remarks>
    public partial class UICarousel : MonoBehaviour,
        IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        #region Inspector

        [SerializeField, Tooltip("Элементы карусели: ключ и префаб. Порядок списка — порядок на полосе.")]
        private CarouselEntry[] entries = new CarouselEntry[0];

        [InfoBox("Контейнер не пуст: при запуске он будет очищен и построен заново (ошибка в лог). " +
                 "После визуальной проверки нажмите «Очистить».", InfoMessageType.Warning,
            VisibleIf = "ShowNotEmptyWarning")]
        [SerializeField, Tooltip("Контейнер экземпляров — только под элементы карусели, без LayoutGroup.")]
        private RectTransform content;

        [SerializeField, Tooltip("Ось раскладки и прокрутки. Вертикальная полоса идёт сверху вниз.")]
        private CarouselAxis axis;

        [SerializeField, Tooltip("Зацикленный режим: после последнего элемента идёт первый.")]
        private bool cyclic;

        [SerializeField, Tooltip("Отступ между соседними элементами (в зацикленном режиме — и на шве).")]
        private float spacing;

        [SerializeField,
         Tooltip("Заход за край в зацикленном режиме: насколько клоны заполняют полосу дальше краёв карусели.")]
        private float overflow = 100f;

        [SerializeField, Tooltip("Дистанция от центра, на которой удалённость равна 1. Больше нуля.")]
        private float range = 500f;

        [SerializeField, Tooltip("Длительность любого перехода, секунды.")]
        private float duration = 0.3f;

        [SerializeField, Tooltip("Плавность перехода.")]
        private EaseType ease = EaseType.OutCubic;

        [SerializeField, Tooltip("Свайп мышью / виртуальным курсором. Выключен — перетаскивание уходит родителю.")]
        private bool swipe = true;

        [SerializeField,
         Tooltip("Множитель свайпа: сдвиг ленты = сдвиг указателя × множитель. 1 — лента идёт за указателем.")]
        private float swipeMultiplier = 1f;

        [SerializeField, Min(0f),
         Tooltip("Инерция броска, секунды: после отпускания лента «докатывается» на скорость отпускания × инерция и " +
                 "встаёт на ближайший к этой точке элемент. 0 — без инерции: на ближайший к центру.")]
        private float inertia;

        [SerializeField, Min(0),
         Tooltip(
             "Наибольшее число элементов, на которое бросок может увести ленту от элемента в центре. 0 — без ограничения.")]
        private int maxThrowItems;

        [SerializeField, ValueDropdown("GetStartKeys"), Tooltip("Стартовый элемент. Пусто — первый.")]
        private string startKey = string.Empty;

        #endregion

        /// <summary>Порог привязки точки прокрутки к цели, единицы полосы. Глазу не виден.</summary>
        private const float SnapEpsilon = 0.01f;

        private readonly CarouselModel _model = new();
        private readonly AsyncTween _tween = new();
        private readonly List<CarouselItem> _items = new();
        private readonly List<DataStorage> _storages = new();

        private RectTransform _self;
        private bool _built;
        private bool _signals;
        private int _op;

        private CarouselAxis _axis;
        private bool _cyclic;
        private float _spacing;
        private float _overflow;
        private float _range;

        private bool _dragging;
        private int _dragPointerId;
        private float _dragStartLocal;
        private float _dragStartScroll;

        /// <summary>Точка прокрутки последнего шага свайпа — без заведения в период (непрерывная)</summary>
        private float _dragLastScroll;

        /// <summary>Время последнего шага свайпа, реальное</summary>
        private float _dragLastTime;

        /// <summary>Сглаженная скорость свайпа, единиц полосы в секунду реального времени</summary>
        private float _dragVelocity;

        /// <summary>Постоянная сглаживания скорости свайпа, секунды</summary>
        private const float VelocitySmoothing = 0.05f;

        /// <summary>Указатель стоял дольше этого перед отпусканием — броска нет, секунды</summary>
        private const float ThrowIdleLimit = 0.1f;

        /// <summary>
        /// Точку прокрутки ставит внешний источник (<see cref="SetScroll"/>): цель — ближайший к центру экземпляр,
        /// повторное включение возвращает на точку, а не на цель. Снимается командой и свайпом.
        /// </summary>
        private bool _free;

        /// <summary>Ключи построенных элементов в порядке полосы, без клонов</summary>
        private readonly List<string> _keys = new();

        /// <summary>
        /// Ключи построенных элементов в порядке полосы, каждый один раз (клоны зацикленного режима не повторяют).
        /// Пропущенные при построении записи сюда не входят. До построения — пусто.
        /// </summary>
        public IReadOnlyList<string> Keys => _keys;

        /// <summary>Иконки построенных элементов по ключу (только заданные)</summary>
        private readonly Dictionary<string, Sprite> _icons = new();

        /// <summary>
        /// Иконка построенного элемента из его записи списка. <c>null</c> — иконка не задана, ключ неизвестен
        /// или карусель ещё не построена.
        /// </summary>
        public Sprite GetIcon(string key) =>
            key != null && _icons.TryGetValue(key, out var icon) ? icon : null;

        /// <summary>Ключ цели прокрутки (<c>""</c>, если элементов нет). Меняется сразу на цели команды.</summary>
        public StringData CurrentKey => _model.CurrentKey;

        /// <summary>Карусель построена (<c>Awake</c> прошёл): точку прокрутки можно читать и ставить.</summary>
        public bool IsBuilt => _built;

        /// <summary>Зацикленный режим — как снят при построении.</summary>
        public bool IsCyclic => _cyclic;

        /// <summary>
        /// Текущая точка прокрутки: координата полосы (от её начала, в локальных единицах), стоящая в центре карусели.
        /// В зацикленном режиме — в пределах <c>[0, StripLength)</c>: при переходе через шов прыгает.
        /// </summary>
        public float Scroll => _model.Scroll;

        /// <summary>Длина полосы; в зацикленном режиме — её период. Пустая полоса — 0.</summary>
        public float StripLength => _model.StripLength;

        #region Commands

        /// <summary>
        /// Прокрутить к ближайшему экземпляру с ключом <paramref name="key"/>. Неизвестный ключ — ошибка в лог, без движения.
        /// </summary>
        public void ScrollTo(string key) => ScrollTo(key, false);

        /// <summary>
        /// Прокрутить к ближайшему экземпляру с ключом <paramref name="key"/>. Неизвестный ключ — ошибка в лог, без движения.
        /// </summary>
        /// <param name="skip">Встать мгновенно, без анимации.</param>
        public void ScrollTo(string key, bool skip)
        {
            var item = FindNearest(key);
            if (item == null)
            {
                LogError($"Key '{key}' not found");
                return;
            }

            MoveTo(item, skip);
        }

        /// <summary>Прокрутить к следующему экземпляру. Без зацикливания на краю — ничего.</summary>
        public void Next() => Step(1);

        /// <summary>Прокрутить к предыдущему экземпляру. Без зацикливания на краю — ничего.</summary>
        public void Prev() => Step(-1);

        /// <summary>
        /// Поставить точку прокрутки напрямую, без анимации — для внешнего источника движения (например,
        /// <see cref="CarouselDriftHandler"/>). Идущая прокрутка и свайп прерываются; цель и фокус переходят к экземпляру,
        /// ближайшему к центру. Без зацикливания точка упирается в края. До построения — ошибка в лог.
        /// </summary>
        /// <param name="value">Координата полосы в центре карусели; в зацикленном режиме заводится в период.</param>
        public void SetScroll(float value)
        {
            if (!_built)
            {
                LogError("SetScroll before the carousel is built — ignored");
                return;
            }

            var op = ++_op;
            _tween.Kill();
            _dragging = false;
            _free = true;

            ApplyScroll(value, false);
            if (op != _op)
                return;

            var nearest = FindNearestToCenter();
            if (!ReferenceEquals(nearest, _model.Target))
                _model.SetTarget(nearest);
        }

        #endregion

        #region Lifecycle

        private void Awake()
        {
            _self = (RectTransform)transform;
            _model.Lock();

            if (content.childCount > 0)
            {
                LogError("Content is not empty — cleared and rebuilt");
                for (var i = content.childCount - 1; i >= 0; i--)
                {
                    var child = content.GetChild(i).gameObject;
                    child.SetActive(false);
                    Destroy(child);
                }
            }

            TakeSnapshot();
            _signals = _range > 0f;
            if (!_signals)
                LogError("Range must be greater than zero — signals are not written");

            BuildItems(prefab => Instantiate(prefab, content, false), Destroy, _items, _storages);
            _model.SetItems(_items);
            _model.ApplyLayout(_spacing, _cyclic);

            // Первый проход идёт впереди клонов: первое появление ключа — его место на полосе
            var seen = new HashSet<string>();
            foreach (var item in _items)
                if (seen.Add(item.Key))
                    _keys.Add(item.Key);

            // Повтор ключа в списке пропускается при построении — иконка берётся из первой записи, как и префаб
            foreach (var entry in entries)
                if (entry != null && seen.Remove(entry.Key) && entry.Icon != null)
                    _icons.Add(entry.Key, entry.Icon);

            _built = true;

            _model.SetTarget(FindStart(_items));
            if (_model.Target != null)
                ApplyScroll(TargetScroll(_model.Target));

            for (var i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                _storages[i].SetData(new object[] { item.Distance, item.Offset, item.Focus });
            }
        }

        private void OnEnable()
        {
            if (!_built)
                return;

            if (_free)
                ApplyScroll(_model.Scroll, false);
            else if (_model.Target != null)
                ApplyScroll(TargetScroll(_model.Target));
        }

        private void OnDisable()
        {
            ++_op;
            _tween.Kill();
            _dragging = false;
        }

        private void OnDestroy() => _tween.Kill();

        #endregion

        #region Swipe

        /// <summary>
        /// При выключенном свайпе (и для любой кнопки, кроме левой) отдаёт перетаскивание родителю: карусель
        /// не перехватывает его и не гасит клики внутри элементов.
        /// </summary>
        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            if (swipe && eventData.button == PointerEventData.InputButton.Left)
                return;

            var parent = transform.parent;
            var handler = parent != null ? ExecuteEvents.GetEventHandler<IDragHandler>(parent.gameObject) : null;
            eventData.pointerDrag = handler;
            if (handler != null)
                ExecuteEvents.Execute(handler, eventData, ExecuteEvents.initializePotentialDrag);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!swipe || eventData.button != PointerEventData.InputButton.Left || _dragging || _items.Count == 0)
                return;
            if (!TryGetLocal(eventData, out var local))
                return;

            ++_op;
            _tween.Kill();
            _dragging = true;
            _free = false;
            _dragPointerId = eventData.pointerId;
            _dragStartLocal = local;
            _dragStartScroll = _model.Scroll;
            _dragLastScroll = _dragStartScroll;
            _dragLastTime = Time.unscaledTime;
            _dragVelocity = 0f;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging || eventData.pointerId != _dragPointerId)
                return;
            if (!TryGetLocal(eventData, out var local))
                return;

            var shift = (local - _dragStartLocal) * swipeMultiplier;
            var value = _axis == CarouselAxis.Horizontal ? _dragStartScroll - shift : _dragStartScroll + shift;
            TrackVelocity(value);
            ApplyScroll(value);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_dragging || eventData.pointerId != _dragPointerId)
                return;

            _dragging = false;
            var velocity = Time.unscaledTime - _dragLastTime > ThrowIdleLimit ? 0f : _dragVelocity;
            if (inertia <= 0f || Mathf.Approximately(velocity, 0f))
            {
                MoveTo(FindNearestToCenter(), false);
                return;
            }

            Throw(velocity);
        }

        /// <summary>
        /// Скорость свайпа по непрерывной точке прокрутки, сглаженная экспоненциально (по реальному времени): рывок
        /// одного кадра не решает бросок
        /// </summary>
        private void TrackVelocity(float value)
        {
            var now = Time.unscaledTime;
            var dt = now - _dragLastTime;
            if (dt <= 0f)
            {
                _dragLastScroll = value;
                return;
            }

            var instant = (value - _dragLastScroll) / dt;
            _dragVelocity = Mathf.Lerp(_dragVelocity, instant, 1f - Mathf.Exp(-dt / VelocitySmoothing));
            _dragLastScroll = value;
            _dragLastTime = now;
        }

        /// <summary>
        /// Бросок: лента «докатывается» на <c>скорость × inertia</c> (не дальше <see cref="maxThrowItems"/> элементов от
        /// элемента в центре) и встаёт на ближайший к этой точке экземпляр. Доводка — одной анимацией в сторону броска;
        /// длительность подобрана так, чтобы начальная скорость доводки (<see cref="EaseType.OutCubic"/>) совпала со
        /// скоростью отпускания, но не короче <c>duration</c>
        /// </summary>
        private void Throw(float velocity)
        {
            var center = FindNearestToCenter();
            if (center == null)
                return;

            var projected = velocity * inertia;
            if (maxThrowItems > 0)
            {
                var limit = OffsetAfterSteps(center, maxThrowItems, velocity > 0f ? 1 : -1);
                projected = velocity > 0f ? Mathf.Min(projected, limit) : Mathf.Max(projected, limit);
            }

            var target = FindNearestOffset(projected, out var offset);
            if (target == null)
            {
                MoveTo(center, false);
                return;
            }

            var throwDuration = Mathf.Max(duration, 3f * Mathf.Abs(offset) / Mathf.Abs(velocity));
            MoveTo(target, false, _model.Scroll + offset, throwDuration);
        }

        /// <summary>
        /// Смещение (от текущей точки прокрутки) экземпляра, отстоящего от <paramref name="from"/> на
        /// <paramref name="steps"/> элементов в сторону <paramref name="direction"/>; без цикла — не дальше края полосы
        /// </summary>
        private float OffsetAfterSteps(CarouselItem from, int steps, int direction)
        {
            var length = _model.StripLength;
            var index = _items.IndexOf(from);
            var offset = CarouselController.Wrap(from.Position - _model.Scroll, _cyclic ? length : 0f);
            for (var i = 0; i < steps; i++)
            {
                var next = index + direction;
                var wrap = 0f;
                if (next < 0 || next >= _items.Count)
                {
                    if (!_cyclic)
                        break;
                    next = (next + _items.Count) % _items.Count;
                    wrap = direction * length;
                }

                offset += _items[next].Position - _items[index].Position + wrap;
                index = next;
            }

            return offset;
        }

        /// <summary>
        /// Экземпляр, ближайший к точке <paramref name="projected"/> (смещение от текущей точки прокрутки), и его
        /// смещение <paramref name="offset"/>. В цикле экземпляр берётся с любым числом оборотов — смещение может быть
        /// больше полупериода; без цикла — как есть
        /// </summary>
        private CarouselItem FindNearestOffset(float projected, out float offset)
        {
            CarouselItem best = null;
            offset = 0f;
            var bestDistance = float.MaxValue;
            var length = _model.StripLength;
            for (var i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                var candidate = item.Position - _model.Scroll;
                if (_cyclic && length > 0f)
                {
                    candidate = CarouselController.Wrap(candidate, length);
                    candidate += length * Mathf.Round((projected - candidate) / length);
                }

                var distance = Mathf.Abs(candidate - projected);
                if (distance >= bestDistance)
                    continue;

                best = item;
                offset = candidate;
                bestDistance = distance;
            }

            return best;
        }

        private bool TryGetLocal(PointerEventData eventData, out float local)
        {
            local = 0f;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_self, eventData.position,
                    eventData.pressEventCamera, out var point))
                return false;

            local = _axis == CarouselAxis.Horizontal ? point.x : point.y;
            return true;
        }

        #endregion

        #region Motion

        private void Step(int direction)
        {
            var target = _model.Target;
            if (target == null)
                return;

            var index = _items.IndexOf(target) + direction;
            if (index < 0 || index >= _items.Count)
            {
                if (!_cyclic)
                    return;
                index = (index + _items.Count) % _items.Count;
            }

            MoveTo(_items[index], false);
        }

        /// <summary>
        /// Единственная точка смены цели командой: цель и фокус — сразу, затем движение. Последняя команда
        /// побеждает: вложенная команда из оповещения сменит поколение, и эта выйдет, а кадры её твина отбросятся.
        /// </summary>
        /// <param name="targetScroll">Точка прокрутки, в которую ехать; не задана — по кратчайшей дуге к экземпляру</param>
        /// <param name="moveDuration">Длительность; не задана — <c>duration</c></param>
        private void MoveTo(CarouselItem item, bool skip, float? targetScroll = null, float? moveDuration = null)
        {
            var op = ++_op;
            _dragging = false;
            _free = false;

            _model.SetTarget(item);
            if (op != _op)
                return;

            var target = targetScroll ?? TargetScroll(item);
            var time = moveDuration ?? duration;
            if (skip || time <= 0f || !isActiveAndEnabled)
            {
                _tween.Kill();
                ApplyScroll(target);
                return;
            }

            _tween.Set(() => _model.Scroll, value =>
                {
                    if (op == _op)
                        ApplyScroll(value);
                }, target, time)
                .SetEase(ease)
                .SetToken(destroyCancellationToken)
                .Run();
        }

        /// <summary>Точка прокрутки, в которой элемент стоит в центре; в цикле — по кратчайшей дуге.</summary>
        private float TargetScroll(CarouselItem item)
        {
            var length = _model.StripLength;
            return _cyclic && length > 0f
                ? _model.Scroll + CarouselController.Wrap(item.Position - _model.Scroll, length)
                : item.Position;
        }

        /// <summary>
        /// Единственный писатель точки прокрутки: приведение, привязка к цели, постановка экземпляров, сигналы.
        /// </summary>
        /// <remarks>
        /// Точка ближе <see cref="SnapEpsilon"/> к цели ставится ровно на цель: последний кадр твина и округления
        /// цикла дают остаток порядка 1e-7, а сигнал удалённости в покое должен быть ровно 0. Внешняя постановка
        /// (<see cref="SetScroll"/>) идёт без привязки: цель у неё следует за точкой, а не наоборот.
        /// </remarks>
        private void ApplyScroll(float value, bool snap = true)
        {
            var length = _model.StripLength;
            if (_cyclic)
            {
                if (length > 0f)
                    value = Mathf.Repeat(value, length);
            }
            else if (_items.Count > 0)
                value = Mathf.Clamp(value, _items[0].Position, _items[_items.Count - 1].Position);

            var target = _model.Target;
            if (snap && target != null &&
                Mathf.Abs(CarouselController.Wrap(target.Position - value, _cyclic ? length : 0f)) <= SnapEpsilon)
                value = target.Position;

            _model.SetScroll(value);
            Place(_model, _items);
            if (_signals)
                _model.ApplySignals(_axis, _range, _cyclic);
        }

        #endregion

        #region Build and layout

        private void TakeSnapshot()
        {
            _axis = axis;
            _cyclic = cyclic;
            _spacing = spacing;
            _overflow = overflow;
            _range = range;
        }

        /// <summary>
        /// Общий путь построения (рантайм и редактор): проверки записей, первый проход, в цикле — клоны целыми
        /// проходами до заполнения размера карусели с заходом за край.
        /// </summary>
        private void BuildItems(Func<GameObject, GameObject> spawn, Action<GameObject> discard,
            List<CarouselItem> items, List<DataStorage> storages)
        {
            items.Clear();
            storages?.Clear();

            var valid = new List<CarouselEntry>();
            var keys = new HashSet<string>();
            var maxSize = 0f;
            var passLength = 0f;

            for (var i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];
                if (entry == null || string.IsNullOrEmpty(entry.Key))
                {
                    LogError($"Entry {i}: empty key — skipped");
                    continue;
                }

                if (!keys.Add(entry.Key))
                {
                    LogError($"Entry {i}: duplicate key '{entry.Key}' — skipped");
                    continue;
                }

                var prefab = entry.Prefab;
                if (prefab == null)
                {
                    LogError($"Entry {i} '{entry.Key}': no prefab — skipped");
                    continue;
                }

                if (prefab.transform is not RectTransform)
                {
                    LogError($"Entry {i} '{entry.Key}': prefab root is not a RectTransform — skipped");
                    continue;
                }

                if (!prefab.TryGetComponent<DataStorage>(out _))
                {
                    LogError($"Entry {i} '{entry.Key}': no DataStorage on the prefab root — skipped");
                    continue;
                }

                var item = SpawnItem(entry, spawn, discard, items, storages);
                if (item == null)
                    continue;

                valid.Add(entry);
                maxSize = Mathf.Max(maxSize, item.Size);
                passLength += item.Size + _spacing;
            }

            if (!_cyclic || valid.Count == 0)
                return;

            if (passLength <= 0f)
            {
                LogError("Pass length must be greater than zero — clones are not built");
                return;
            }

            var required = AxisSize(_self.rect.size) + 2f * _overflow + maxSize;
            var passes = Mathf.CeilToInt(required / passLength);
            for (var pass = 1; pass < passes; pass++)
            for (var i = 0; i < valid.Count; i++)
                SpawnItem(valid[i], spawn, discard, items, storages);
        }

        private CarouselItem SpawnItem(CarouselEntry entry, Func<GameObject, GameObject> spawn,
            Action<GameObject> discard, List<CarouselItem> items, List<DataStorage> storages)
        {
            var instance = spawn(entry.Prefab);
            var rect = (RectTransform)instance.transform;
            var size = rect.rect.size;
            var along = AxisSize(size);
            if (along <= 0f)
            {
                LogError($"'{entry.Key}': size along the axis must be greater than zero — skipped");
                discard(instance);
                return null;
            }

            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;

            var item = CarouselController.CreateItem(entry.Key, rect, along);
            items.Add(item);
            storages?.Add(instance.GetComponent<DataStorage>());
            return item;
        }

        /// <summary>
        /// Ставит центры экземпляров на ось через центр карусели по их смещению от точки прокрутки
        /// (в цикле — заведённому в период), с учётом pivot.
        /// </summary>
        private void Place(CarouselModel model, IReadOnlyList<CarouselItem> items)
        {
            var center = (Vector2)content.InverseTransformPoint(_self.TransformPoint(_self.rect.center))
                         - content.rect.center;
            var period = _cyclic ? model.StripLength : 0f;
            var half = new Vector2(0.5f, 0.5f);

            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var delta = CarouselController.Wrap(item.Position - model.Scroll, period);
                var along = _axis == CarouselAxis.Horizontal ? new Vector2(delta, 0f) : new Vector2(0f, -delta);
                var rect = item.Rect;
                rect.anchoredPosition = center + along + Vector2.Scale(rect.pivot - half, rect.sizeDelta);
            }
        }

        private float AxisSize(Vector2 size) => _axis == CarouselAxis.Horizontal ? size.x : size.y;

        #endregion

        #region Queries

        private CarouselItem FindStart(IReadOnlyList<CarouselItem> items)
        {
            if (items.Count == 0)
                return null;
            if (string.IsNullOrEmpty(startKey))
                return items[0];

            for (var i = 0; i < items.Count; i++)
                if (items[i].Key == startKey)
                    return items[i];

            LogError($"Start key '{startKey}' not found — the first element is used");
            return items[0];
        }

        private CarouselItem FindNearest(string key)
        {
            CarouselItem best = null;
            var bestDistance = float.MaxValue;
            var period = _cyclic ? _model.StripLength : 0f;
            for (var i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                if (item.Key != key)
                    continue;

                var distance = Mathf.Abs(CarouselController.Wrap(item.Position - _model.Scroll, period));
                if (distance >= bestDistance)
                    continue;

                best = item;
                bestDistance = distance;
            }

            return best;
        }

        private CarouselItem FindNearestToCenter()
        {
            CarouselItem best = null;
            var bestDistance = float.MaxValue;
            var period = _cyclic ? _model.StripLength : 0f;
            for (var i = 0; i < _items.Count; i++)
            {
                var distance = Mathf.Abs(CarouselController.Wrap(_items[i].Position - _model.Scroll, period));
                if (distance >= bestDistance)
                    continue;

                best = _items[i];
                bestDistance = distance;
            }

            return best;
        }

        #endregion

        private void LogError(string message) => Debug.LogError($"[UICarousel] {message} ({name})", this);
    }
}