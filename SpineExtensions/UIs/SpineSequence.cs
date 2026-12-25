using System;
using System.Linq;
using Sirenix.OdinInspector;
using Spine;
using Spine.Unity;
using UnityEngine;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.Choreography.Handlers;
using Vortex.Sdk.Core.GameCore;
using Vortex.Unity.AppSystem.System.TimeSystem;
using Vortex.Unity.ConditionsLogic.Model;
using Animation = Spine.Animation;
using AnimationState = Spine.AnimationState;

namespace Vortex.SpineExtensions.UIs
{
    /// <summary>
    /// Компонент слоя точки хореографии: цепочка анимаций Spine с учётом исходного состояния канала.
    ///
    /// Включение слоя: выбор шагов — первая ветка (<see cref="branches"/>), чьи условия выполнены; ни одна не подошла —
    /// основные шаги (<see cref="steps"/>, ветка «иначе»), если выполнены условия входа (<see cref="conditions"/>), иначе
    /// ничего. Выбор — один раз при включении, по исходному состоянию канала. Выбраны пустые шаги (ветка без шагов) —
    /// ничего не играть, цепочка завершается в конце кадра. Иначе шаги проигрываются по очереди — каждый вход заново,
    /// даже если последняя анимация цепочки уже стоит на канале (раннего выхода нет). Конец шага — его время
    /// (<see cref="GameTimer"/>, на паузе игры отсчёт заморожен) либо, при времени 0, событие Spine <c>Complete</c> его
    /// анимации (у последнего — конец первого цикла; переход — в ближайшем <c>LateUpdate</c> <see cref="TimeController"/>).
    /// По концу шага ставится следующий и вызывается колбек шага; по концу последнего — колбек последнего шага, затем
    /// завершение цепочки. Последний шаг — в цикле или застывает (цикл последнего шага выбранной ветки); застывший с
    /// <see cref="clearOnEnd"/> — по его концу канал очищается (пустая анимация, ключи к позе настройки); слой выключен
    /// посреди цепочки — канал очищается по концу текущей анимации.
    ///
    /// Завершение цепочки отпускает этап точки (держатель). Объявление времени (<see cref="declareTime"/>) — длительность
    /// выбранной цепочки по данным скелета, синхронно при включении слоя.
    ///
    /// Канал перехватили (чужая анимация на канале, <c>ClearTrack</c>) — цепочка сорвана, завершения нет (этап держится
    /// до клапана). Выключение слоя отменяет цепочку (шаг, ещё ждущий в очереди Spine, снимается), играющую анимацию не
    /// трогает.
    ///
    /// Хранилище длительности (<see cref="IDataStorage"/>): по типу <see cref="FloatData"/> отдаёт длительность цепочки,
    /// секунды, — та же, что объявляется как время точки. Пока слой включён — выбранной при включении цепочки, иначе —
    /// той, что выбралась бы сейчас. Посчитать нельзя (нет данных скелета или анимации шага) — <c>null</c>. Значение
    /// пересчитывается при каждом запросе и при включении слоя; писать в него снаружи нельзя (заперто ключом).
    /// </summary>
    public sealed class SpineSequence : ChoreographyStageItem, IDataStorage
#if UNITY_EDITOR
        , ISpineAnimationNames
#endif
    {
        private const string LogTag = "[SpineSequence]";

        #region Params

        [SerializeField, HideIf("@spine==null&&spineAnimation!=null")]
        private SkeletonGraphic spine;

        [SerializeField, HideIf("@spine!=null")]
        private SkeletonAnimation spineAnimation;

        [SerializeField, OnInspectorGUI("BindSteps", false), InfoBox("$GetBranchesInfo")]
        [Tooltip("Ветки: проверяются по порядку при включении слоя, играет первая подходящая. Пусто — без веток.")]
        private SpineSequenceBranch[] branches = new SpineSequenceBranch[0];

        [SerializeField, OnInspectorGUI("BindSteps", false),
         Tooltip("Шаги цепочки по порядку (при ветках — ветка «иначе»). Последний — целевое состояние.")]
        private SpineSequenceStep[] steps = new SpineSequenceStep[0];

        [SerializeField, Tooltip("Последний шаг в цикле. Выключено — застывает на последнем кадре.")]
        private bool loopLast = true;

        [SerializeField, Tooltip("Объявить время точки: длительность выбранной цепочки по данным скелета.")]
        private bool declareTime;

        [FoldoutGroup("Дополнительно"), SerializeField, Range(0, 10), Tooltip("Канал (track) вывода анимации.")]
        private int channel;

        [FoldoutGroup("Дополнительно"), SerializeField,
         Tooltip("Очистить канал по концу цепочки, если последний шаг не в цикле: пустая анимация возвращает ключи " +
                 "к позе настройки. Слой выключен раньше — по концу текущей анимации. Для эффектов, чей последний " +
                 "кадр остаётся видимым.")]
        private bool clearOnEnd;

        [FoldoutGroup("Дополнительно"), SerializeField,
         Tooltip("Первый шаг — в очередь за концом текущего цикла канала. Выключено — сразу.")]
        private bool waitCycleEnd;

        [FoldoutGroup("Дополнительно"), SerializeField,
         Tooltip("Условия входа основных шагов (ветки «иначе»): проверяются один раз при включении слоя, если не " +
                 "подошла ни одна ветка. Не выполнены — цепочка не запускается.")]
        private OneShotConditions conditions = new();

        #endregion

        #region Run state

        private AnimationState _state;
        private Animation[] _animations;

        /// <summary>Выбранные шаги; <c>null</c> — играть нечего (ни одна ветка не подошла и условия входа не выполнены)</summary>
        private SpineSequenceStep[] _steps;

        /// <summary>Цикл последнего шага выбранной ветки</summary>
        private bool _loopLast;

        /// <summary>Текущий шаг</summary>
        private int _index;

        /// <summary>Запись текущего шага; null — цепочка не идёт</summary>
        private TrackEntry _entry;

        /// <summary>Таймер времени текущего шага</summary>
        private GameTimer _timer;

        /// <summary>Выбор шагов этого включения слоя сделан; сбрасывается выключением</summary>
        private bool _hasSelection;

        /// <summary>Ключ записи длительности: пишет только этот компонент</summary>
        private readonly object _durationKey = new();

        /// <summary>Длительность цепочки для хранилища; создаётся при первом обращении</summary>
        private FloatData _duration;

        #endregion

        /// <summary>Канал (track) вывода анимации.</summary>
        public int Channel => channel;

        /// <summary>Ссылка на длительность не пересоздаётся — событие не поднимается.</summary>
        public event Action OnUpdateLink
        {
            add { }
            remove { }
        }

        /// <summary>
        /// Длительность цепочки по типу <see cref="FloatData"/>; другие типы и длительность, которую не посчитать, —
        /// <c>null</c>.
        /// </summary>
        public T GetData<T>() where T : class
        {
            if (typeof(T) != typeof(FloatData))
                return null;

            SpineSequenceStep[] selected;
            if (_hasSelection)
                selected = _steps;
            else if (!Select(out selected, out _))
                selected = null;

            var seconds = selected == null ? 0f : ComputeDuration(selected, out _);
            return float.IsNaN(seconds) ? null : WriteDuration(seconds) as T;
        }

        /// <summary>Записать длительность в хранилище (создать его и запереть ключом при первом обращении)</summary>
        private FloatData WriteDuration(float seconds)
        {
            if (_duration == null)
            {
                _duration = new FloatData(seconds);
                _duration.SetOwner(_durationKey);
            }
            else
                _duration.Set(seconds, _durationKey);

            return _duration;
        }

        /// <inheritdoc />
        public override bool DeclaresStageTime => declareTime;

        private Component Skeleton => spine != null ? spine : spineAnimation;

        private int LastIndex => _steps.Length - 1;

        /// <inheritdoc />
        protected override void Begin()
        {
            Cancel();
            _hasSelection = true;
            if (!Select(out _steps, out _loopLast))
            {
                // Играть нечего — время 0 (точку не держит), цепочка не запускается
                _duration?.Set(0f, _durationKey);
                if (declareTime)
                    DeclareTime(0f);
                TimeController.Call(Complete, this);
                return;
            }

            DeclareSequenceTime();

            if (_steps.Length == 0)
            {
                // Без веток пустые шаги — ошибка настройки; пустая ветка — «ничего не играть»
                if (branches.Length == 0)
                {
                    LogError(Skeleton, "шаги не заданы");
                    return;
                }

                TimeController.Call(Complete, this);
                return;
            }

            if (!TryPrepare(out var skeleton, out _state, out _animations))
                return;

            // Каждый вход проигрывает цепочку заново — даже если её последняя анимация уже на канале
            var current = SpineCompat.GetTrack(_state, channel);
            _index = 0;
            if (waitCycleEnd && current != null)
            {
                _state.ClearNext(current);
                Watch(_state.AddAnimation(channel, _animations[0], IsLoop(0), 0f), false);
                return;
            }

            Play();
            SpineCompat.ApplyPose(skeleton);
        }

        /// <inheritdoc />
        protected override void End()
        {
            // Слой выключен посреди цепочки: анимация доигрывает, канал очищается по её концу — кадр не застывает
            if (clearOnEnd && !_loopLast && _entry != null && SpineCompat.GetTrack(_state, channel) == _entry)
                _state.AddEmptyAnimation(channel, 0f, 0f);
            Cancel();
            _hasSelection = false;
        }

        private void OnDestroy() => Cancel();

        /// <summary>
        /// Выбор шагов по текущему состоянию: первая ветка с выполненными условиями; ни одной — основные шаги, если
        /// выполнены условия входа. <c>false</c> — играть нечего
        /// </summary>
        private bool Select(out SpineSequenceStep[] selected, out bool loop)
        {
            foreach (var branch in branches)
            {
                if (branch == null || !branch.Conditions.Check())
                    continue;
                selected = branch.Steps;
                loop = branch.LoopLast;
                return true;
            }

            if (!conditions.Check())
            {
                selected = null;
                loop = false;
                return false;
            }

            selected = steps;
            loop = loopLast;
            return true;
        }

        /// <summary>
        /// Длительность выбранной цепочки — в хранилище и, с <see cref="declareTime"/>, время точки. Не посчитать —
        /// ошибка в лог (только при объявлении), ничего не пишется.
        /// </summary>
        private void DeclareSequenceTime()
        {
            var seconds = ComputeDuration(_steps, out var reason);
            if (float.IsNaN(seconds))
            {
                if (declareTime)
                    LogError(Skeleton, $"{reason} — время точки не объявлено");
                return;
            }

            if (_duration != null)
                _duration.Set(seconds, _durationKey);
            if (declareTime)
                DeclareTime(seconds);
        }

        /// <summary>
        /// Длительность шагов по данным скелета: время шага, если оно больше 0, иначе длина его анимации (у последнего
        /// шага — один цикл). <c>TimeScale</c> и ожидание конца цикла не учитываются. Пустые шаги — 0. Данных скелета
        /// или анимации шага нет — <c>NaN</c> и причина.
        /// </summary>
        private float ComputeDuration(SpineSequenceStep[] selected, out string reason)
        {
            reason = null;
            if (selected.Length == 0)
                return 0f;

            var state = Skeleton != null ? SpineCompat.GetAnimationState(Skeleton) : null;
            if (state == null)
            {
                reason = "данные скелета не готовы";
                return float.NaN;
            }

            var data = state.Data.SkeletonData;
            var total = 0f;
            foreach (var step in selected)
            {
                if (step.Duration > 0f)
                {
                    total += step.Duration;
                    continue;
                }

                var animation = string.IsNullOrEmpty(step.Animation) ? null : data.FindAnimation(step.Animation);
                if (animation == null)
                {
                    reason = $"анимации «{step.Animation}» нет в скелете";
                    return float.NaN;
                }

                total += animation.Duration;
            }

            return total;
        }

        #region Run

        /// <summary>Поставить текущий шаг на канал</summary>
        private void Play()
        {
            var entry = _state.SetAnimation(channel, _animations[_index], IsLoop(_index));
            // Обработчик события Spine внутри SetAnimation мог перехватить канал
            if (SpineCompat.GetTrack(_state, channel) == entry)
                Watch(entry, true);
        }

        /// <summary>Подписка на запись шага; время шага — таймер от старта записи</summary>
        private void Watch(TrackEntry entry, bool started)
        {
            _entry = entry;
            entry.Interrupt += OnBroken;
            entry.Dispose += OnBroken;

            if (_steps[_index].Duration <= 0f)
                entry.Complete += OnComplete;
            else if (started)
                StartTimer();
            else
                entry.Start += OnQueuedStart;
        }

        private void OnQueuedStart(TrackEntry entry)
        {
            entry.Start -= OnQueuedStart;
            StartTimer();
        }

        /// <summary>Время шага — игровой таймер: на паузе игры отсчёт заморожен.</summary>
        private void StartTimer() => _timer = new GameTimer(_steps[_index].Duration, Advance);

        /// <summary>
        /// Конец анимации шага. Переход — в ближайшем <c>LateUpdate</c> <see cref="TimeController"/>, вне рассылки
        /// событий Spine: иначе шаг с анимацией нулевой длины завершался бы в той же рассылке, где поставлен
        /// </summary>
        private void OnComplete(TrackEntry entry) => TimeController.Accumulate(Advance, this);

        /// <summary>Чужая анимация на канале или запись снята — цепочка сорвана</summary>
        private void OnBroken(TrackEntry entry) => Cancel();

        /// <summary>Шаг завершён: следующий шаг и колбек завершённого; после последнего — колбек шага и завершение</summary>
        private void Advance()
        {
            var done = _index;
            Unwatch();

            if (done == LastIndex)
            {
                // Застывший последний кадр не остаётся на экране: пустая анимация — к позе настройки
                if (clearOnEnd && !_loopLast)
                    _state.SetEmptyAnimation(channel, 0f);
                // Завершение — в очередь до колбека шага: если тот сменит точку, выключение слоя его снимет
                TimeController.Call(Complete, this);
                _steps[done].OnComplete.Invoke();
                return;
            }

            _index = done + 1;
            Play();
            _steps[done].OnComplete.Invoke();
        }

        private void Unwatch()
        {
            if (_timer != null)
            {
                _timer.Dispose();
                _timer = null;
            }

            if (_entry == null)
                return;

            _entry.Start -= OnQueuedStart;
            _entry.Complete -= OnComplete;
            _entry.Interrupt -= OnBroken;
            _entry.Dispose -= OnBroken;
            _entry = null;
        }

        private void Cancel()
        {
            TimeController.RemoveCall(this);

            var entry = _entry;
            var previous = entry?.Previous;
            Unwatch();

            // Шаг ещё ждёт в очереди Spine (waitCycleEnd) — снять его, иначе он проиграется уже без цепочки
            if (previous != null && previous.Next == entry)
                _state.ClearNext(previous);
        }

        private bool IsLoop(int index) => index == LastIndex && _loopLast;

        #endregion

        #region Prepare

        /// <summary>
        /// Готовность выбранных шагов: скелет назначен, есть состояние анимации, все анимации шагов есть в скелете.
        /// При отказе — ошибка в лог, канал не трогается
        /// </summary>
        private bool TryPrepare(out Component skeleton, out AnimationState state, out Animation[] animations)
        {
            state = null;
            animations = null;
            skeleton = Skeleton;

            if (skeleton == null)
            {
                LogError(null, "скелет не назначен или уничтожен");
                return false;
            }

            state = SpineCompat.GetAnimationState(skeleton);
            if (state == null)
            {
                LogError(skeleton, "у скелета нет состояния анимации (данные не загружены)");
                return false;
            }

            var data = state.Data.SkeletonData;
            animations = new Animation[_steps.Length];
            for (var i = 0; i < _steps.Length; i++)
            {
                var name = _steps[i].Animation;
                animations[i] = string.IsNullOrEmpty(name) ? null : data.FindAnimation(name);
                if (animations[i] != null)
                    continue;

                LogError(skeleton, $"анимации шага {i} «{name}» нет в скелете");
                return false;
            }

            return true;
        }

        private void LogError(Component skeleton, string reason)
        {
            var skeletonName = skeleton != null ? skeleton.name : "—";
            Debug.LogError($"{LogTag} «{name}»: {reason}. Канал {channel}, скелет «{skeletonName}».",
                skeleton != null ? skeleton : this);
        }

        #endregion

#if UNITY_EDITOR

        /// <summary>
        /// Предпросмотр вне Play Mode: сразу последний шаг ветки «иначе» (основных шагов), без условий и колбеков; их нет —
        /// первой ветки с шагами
        /// </summary>
        [Button("Предпросмотр"), DisableInPlayMode]
        private void PreviewLast()
        {
            var skeleton = Skeleton;
            var preview = steps;
            var loop = loopLast;
            if (preview.Length == 0)
            {
                var branch = branches.FirstOrDefault(b => b != null && b.Steps.Length > 0);
                if (branch != null)
                {
                    preview = branch.Steps;
                    loop = branch.LoopLast;
                }
            }

            if (skeleton == null || preview.Length == 0)
                return;

            var state = SpineCompat.GetAnimationState(skeleton);
            var animation = state?.Data.SkeletonData.FindAnimation(preview[^1].Animation ?? string.Empty);
            if (animation == null)
                return;

            state.SetAnimation(channel, animation, loop);
            SpineCompat.ApplyPose(skeleton);
        }

        /// <summary>Имена анимаций скелета для выпадашек шагов</summary>
        public string[] GetListAnimations()
        {
            var data = spine != null
                ? spine.SkeletonData
                : spineAnimation != null
                    ? spineAnimation.SkeletonDataAsset?.GetSkeletonData(true)
                    : null;

            return data == null ? new string[0] : data.Animations.Select(a => a.Name).ToArray();
        }

        /// <summary>Шагам и веткам — ссылку на владельца: источник имён анимаций</summary>
        private void BindSteps()
        {
            foreach (var step in steps)
                if (step != null)
                    step.Owner = this;
            foreach (var branch in branches)
                if (branch != null)
                    branch.Owner = this;
        }

        /// <summary>Описание текущей настройки веток для <c>InfoBox</c></summary>
        private string GetBranchesInfo() => branches.Length == 0
            ? "Без веток: играют шаги ниже, если выполнены условия входа (Дополнительно)."
            : $"Веток: {branches.Length}. При включении слоя играет первая ветка, чьи условия выполнены (по исходной " +
              "анимации канала); ни одна не подошла — шаги ниже («иначе»), если выполнены условия входа. Ветка без " +
              "шагов — ничего не играть, цепочка сразу завершается.";

#endif
    }
}
