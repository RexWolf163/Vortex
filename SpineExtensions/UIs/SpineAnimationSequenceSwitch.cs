using System;
using System.Linq;
using Sirenix.OdinInspector;
using Spine;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Events;
using Vortex.Sdk.Core.GameCore;
using Vortex.Unity.AppSystem.System.TimeSystem;
using Vortex.Unity.ConditionsLogic.Model;
using Vortex.Unity.UI.StateSwitcher;
using Animation = Spine.Animation;
using AnimationState = Spine.AnimationState;

namespace Vortex.SpineExtensions.UIs
{
    /// <summary>
    /// Переход скелета Spine в анимированное состояние цепочкой анимаций с учётом исходного состояния.
    ///
    /// <c>Set</c>: выбор шагов — первая ветка (<see cref="branches"/>), чьи условия выполнены; ни одна не подошла —
    /// основные шаги (<see cref="steps"/>, ветка «иначе»), если выполнены условия входа (<see cref="conditions"/>), иначе
    /// ничего. Выбор — один раз при включении состояния, по исходному состоянию канала. Выбраны пустые шаги (ветка без
    /// шагов) — ничего не играть, колбек цепочки в конце кадра. На канале уже стоит последняя анимация выбранных шагов —
    /// ранний выход (колбек цепочки в конце кадра); иначе шаги проигрываются по очереди. Конец шага — его время
    /// (<see cref="GameTimer"/>, на паузе игры отсчёт заморожен) либо, при времени 0, событие Spine <c>Complete</c> его
    /// анимации (у последнего — конец первого цикла; переход — в ближайшем <c>LateUpdate</c> <see cref="TimeController"/>).
    /// По концу шага ставится следующий и вызывается колбек шага; по концу последнего — колбеки последнего шага и цепочки.
    /// Колбеки вызываются вне рассылки событий Spine. Последний шаг — в цикле или застывает (цикл последнего шага
    /// выбранной ветки); застывший с <see cref="clearOnEnd"/> — по его концу канал очищается (пустая анимация, ключи к
    /// позе настройки).
    ///
    /// Канал перехватили (чужая анимация на канале, <c>ClearTrack</c>) — цепочка сорвана, колбеков дальше нет.
    /// <c>DefaultState</c> отменяет цепочку (шаг, ещё ждущий в очереди Spine, снимается) и сбрасывает выбор ветки, играющую
    /// анимацию не трогает. Вне Play Mode <c>Set</c> сразу ставит последний шаг ветки «иначе» (предпросмотр), без условий
    /// и колбеков
    /// </summary>
    [Serializable]
    public class SpineAnimationSequenceSwitch : StateItem
    {
        private const string LogTag = "[SpineAnimationSequence]";

        #region Params

        [SerializeField, HideIf("@spine==null&&spineAnimation!=null")]
        private SkeletonGraphic spine;

        [SerializeField, HideIf("@spine!=null")]
        private SkeletonAnimation spineAnimation;

        [SerializeField, OnInspectorGUI("BindSteps", false), InfoBox("$GetBranchesInfo")]
        [Tooltip("Ветки: проверяются по порядку при включении состояния, играет первая подходящая. Пусто — без веток.")]
        private SpineSequenceBranch[] branches = new SpineSequenceBranch[0];

        [SerializeField, OnInspectorGUI("BindSteps", false),
         Tooltip("Шаги цепочки по порядку (при ветках — ветка «иначе»). Последний — целевое состояние.")]
        private SpineSequenceStep[] steps = new SpineSequenceStep[0];

        [SerializeField, Tooltip("Последний шаг в цикле. Выключено — застывает на последнем кадре.")]
        private bool loopLast = true;

        [FoldoutGroup("Дополнительно"), SerializeField,
         Tooltip("Вызывается по завершении цепочки, а также при раннем выходе и пустой ветке (в конце кадра).")]
        private UnityEvent onSequenceComplete = new();

        [FoldoutGroup("Дополнительно"), SerializeField, Range(0, 10), Tooltip("Канал (track) вывода анимации.")]
        private int channel;

        [FoldoutGroup("Дополнительно"), SerializeField,
         Tooltip("Очистить канал по концу цепочки, если последний шаг не в цикле: пустая анимация возвращает ключи " +
                 "к позе настройки. Для эффектов, чей последний кадр остаётся видимым.")]
        private bool clearOnEnd;

        [FoldoutGroup("Дополнительно"), SerializeField,
         Tooltip("Первый шаг — в очередь за концом текущего цикла канала. Выключено — сразу.")]
        private bool waitCycleEnd;

        [FoldoutGroup("Дополнительно"), SerializeField,
         Tooltip("Условия входа основных шагов (ветки «иначе»): проверяются один раз при включении состояния, если не " +
                 "подошла ни одна ветка. Не выполнены — цепочка не запускается.")]
        private OneShotConditions conditions = new();

        #endregion

        #region Run state

        private AnimationState _state;
        private Animation[] _animations;

        /// <summary>Выбор этого включения состояния сделан (<see cref="Set"/>); сбрасывается в <see cref="DefaultState"/></summary>
        private bool _hasSelection;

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

        #endregion

        private Component Skeleton => spine != null ? spine : spineAnimation;

        private int LastIndex => _steps.Length - 1;

        public override void Set()
        {
            Cancel();
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                PreviewLast();
                return;
            }
#endif
            _hasSelection = true;
            if (!Select(out _steps, out _loopLast))
                return;

            if (_steps.Length == 0)
            {
                // Без веток пустые шаги — ошибка настройки; пустая ветка — «ничего не играть»
                if (branches.Length == 0)
                {
                    LogError(Skeleton, "шаги не заданы");
                    return;
                }

                TimeController.Call(onSequenceComplete.Invoke, this);
                return;
            }

            if (!TryPrepare(out var skeleton, out _state, out _animations))
                return;

            var current = SpineCompat.GetTrack(_state, channel);
            if (current != null && !current.IsEmptyAnimation && current.Animation.Name == _animations[LastIndex].Name)
            {
                // Состояние уже достигнуто: снять чужой хвост очереди, колбек — вне переключения свитчера
                _state.ClearNext(current);
                TimeController.Call(onSequenceComplete.Invoke, this);
                return;
            }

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

        public override void DefaultState()
        {
            Cancel();
            _hasSelection = false;
        }

        public override void Dispose()
        {
            Cancel();
            _hasSelection = false;
            base.Dispose();
        }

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

        /// <summary>Время шага — игровой таймер: на паузе игры отсчёт заморожен</summary>
        private void StartTimer() => _timer = new GameTimer(_steps[_index].Duration, Advance);

        /// <summary>
        /// Конец анимации шага. Переход — в ближайшем <c>LateUpdate</c> <see cref="TimeController"/>, вне рассылки
        /// событий Spine: иначе шаг с анимацией
        /// нулевой длины завершался бы в той же рассылке, где поставлен
        /// </summary>
        private void OnComplete(TrackEntry entry) => TimeController.Accumulate(Advance, this);

        /// <summary>Чужая анимация на канале или запись снята — цепочка сорвана</summary>
        private void OnBroken(TrackEntry entry) => Cancel();

        /// <summary>Шаг завершён: следующий шаг и колбек завершённого; после последнего — колбеки цепочки</summary>
        private void Advance()
        {
            var done = _index;
            Unwatch();

            if (done == LastIndex)
            {
                // Застывший последний кадр не остаётся на экране: пустая анимация — к позе настройки
                if (clearOnEnd && !_loopLast)
                    _state.SetEmptyAnimation(channel, 0f);
                // Колбек цепочки — в очередь до колбека шага: если тот переключит свитчер, Cancel его снимет
                TimeController.Call(onSequenceComplete.Invoke, this);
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

        /// <summary>
        /// Длительность цепочки по данным скелета, секунды: сумма выбранных шагов — время шага, если оно больше 0, иначе
        /// длина его анимации (у последнего шага — один цикл). <c>TimeScale</c> и ожидание конца цикла не учитываются.
        /// Выбор — сделанный в этом включении состояния (<see cref="Set"/> уже был), иначе — по текущему состоянию канала,
        /// как его сделает <see cref="Set"/>. Играть нечего (ни одна ветка не подошла и условия входа не выполнены, пустая
        /// ветка) — 0. Без веток и без шагов, нет скелета, состояния анимации или анимации шага — <c>NaN</c>.
        /// </summary>
        internal float GetSequenceDuration()
        {
            SpineSequenceStep[] selected;
            if (_hasSelection)
                selected = _steps;
            else if (!Select(out selected, out _))
                selected = null;

            if (selected == null)
                return 0f;
            if (selected.Length == 0)
                return branches.Length == 0 ? float.NaN : 0f;

            var skeleton = Skeleton;
            if (skeleton == null)
                return float.NaN;

            var state = SpineCompat.GetAnimationState(skeleton);
            if (state == null)
                return float.NaN;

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
                    return float.NaN;
                total += animation.Duration;
            }

            return total;
        }

        private void LogError(Component skeleton, string reason)
        {
            var skeletonName = skeleton != null ? skeleton.name : "—";
            Debug.LogError($"{LogTag} {reason}. Канал {channel}, скелет «{skeletonName}».", skeleton);
        }

        #endregion

#if UNITY_EDITOR

        /// <summary>
        /// Предпросмотр вне Play Mode: сразу последний шаг ветки «иначе» (основных шагов), без условий и колбеков; их нет —
        /// первой ветки с шагами
        /// </summary>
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

        public override bool IsValid()
        {
            if (Skeleton == null || (steps.Length == 0 && branches.Length == 0))
                return false;

            var animations = GetListAnimations();
            // Данные скелета не заданы или пусты — выбирать не из чего, имена не проверяются
            if (animations.Length == 0)
                return true;

            return branches.All(branch => branch != null && StepsValid(branch.Steps, animations))
                   && StepsValid(steps, animations);
        }

        private static bool StepsValid(SpineSequenceStep[] list, string[] animations) =>
            list.All(step => step != null && animations.Contains(step.Animation));

        public override string DropDownItemName => "Spine Animation Sequence";
        public override string DropDownGroupName => "Animator Control";

        public override StateItem Clone()
        {
            return new SpineAnimationSequenceSwitch
            {
                spine = spine,
                spineAnimation = spineAnimation,
                branches = branches.Where(branch => branch != null).Select(branch => branch.Clone()).ToArray(),
                steps = steps.Select(step => step.Clone()).ToArray(),
                loopLast = loopLast,
                onSequenceComplete = onSequenceComplete,
                channel = channel,
                clearOnEnd = clearOnEnd,
                waitCycleEnd = waitCycleEnd
                // Условия не копируются: их элементы — [SerializeReference], общая ссылка склеила бы условия
                // двух состояний
            };
        }

        /// <summary>Имена анимаций скелета для выпадашек шагов</summary>
        internal string[] GetListAnimations()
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
            : $"Веток: {branches.Length}. При включении состояния играет первая ветка, чьи условия выполнены (по " +
              "исходной анимации канала); ни одна не подошла — шаги ниже («иначе»), если выполнены условия входа. " +
              "Ветка без шагов — ничего не играть, цепочка сразу завершается.";

#endif
    }
}
