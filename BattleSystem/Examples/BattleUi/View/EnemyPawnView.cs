using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BattleUi.Models;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Unity.AppSystem.System.TimeSystem;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.Misc;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// Анимации пешки противника — ось состояний <see cref="EnemyPawnState"/> на свитчере.
    /// <list type="bullet">
    /// <item>Своё применение (<see cref="BattleShowBus.OnShowCreated"/>) — запрос <c>Attack</c> с показом. Когда очередь
    /// доходит до него, шина показа получает начало атаки (<see cref="BattleShowBus.StartAttack"/>) — по нему запускается
    /// хореография удара. Применение прошло до создания пешки — она догоняет его при появлении (<see cref="Appear"/>):
    /// запрос <c>Attack</c> встаёт за появлением. Показ закрыт раньше, чем до него дошла очередь, — его запрос
    /// снимается.</item>
    /// <item>Удар по себе (<see cref="BattleShowBus.OnTargetShown"/>) — реакция по исходу: урон — <c>Damaged</c>, без
    /// урона — <c>NoDamage</c>, лечение — <c>Healed</c>, повышение сопротивления — <c>Resisted</c>, эффект без
    /// своего типа (бафф, дебафф) — <c>Affected</c>, уворот — <c>Dodge</c>. Урон, после которого здоровья не осталось, —
    /// <c>Knockout</c> вместо <c>Damaged</c>. Своя способность по себе реакции не даёт — кроме <c>Knockout</c>.</item>
    /// <item>Нокаут — состояние покоя, как Idle: пока здоровья нет, после разовых состояний пешка возвращается в
    /// Knockout, а не в Idle, и остаётся в нём; поднятый боец (лечение из нокаута) после реакции уходит в Idle.</item>
    /// <item>Покой — по здоровью на экране (<see cref="BattleShowBus.GetShownHealth"/>): пешка не ложится и не встаёт
    /// раньше удара. Сверка — в конце кадра по <see cref="BattleShowBus.OnShownChanged"/>, если пешка в покое: пал —
    /// Knockout, поднялся — Idle. Скрытая пешка — ничего.</item>
    /// <item><see cref="Play"/> — запрос в очередь: идёт состояние — запрос ждёт, иначе выполняется сразу. Любое
    /// запрошенное состояние, в том числе длительное (Hidden, Idle), ждёт <see cref="CompleteAnimation"/> (его зовут
    /// хэндлеры слоя состояния) — это минимальная длительность анимации. Вызов закрывает текущий запрос и открывает
    /// следующий.</item>
    /// <item>Очередь пуста: после Disappear — Hidden (пешка ушла с поля), после прочих разовых состояний — возврат в Idle;
    /// оба тоже ждут <see cref="CompleteAnimation"/> (минимальная длительность Idle между действиями); после Idle или
    /// Hidden пешка остаётся в нём без ожидания — новый запрос выполняется сразу.</item>
    /// <item>То же состояние подряд проигрывается заново.</item>
    /// <item>Удерживаемый запрос (<see cref="Appear"/> с <c>hold</c>) стоит в очереди, но не начинается, пока его не
    /// отпустят (<see cref="ReleaseAppear"/>): очередь на нём останавливается, запросы за ним ждут. Так появление при
    /// сборке боя занимает место в очереди сразу, а играет после стартовой паузы стороны.</item>
    /// <item>Пешка скрыта (<see cref="EnemyPawnState.Hidden"/>), пока её не покажут (<see cref="Appear"/>). Начальное
    /// состояние при включении (Hidden, у показанной пешки — Idle) — тоже запрос: ждёт <see cref="CompleteAnimation"/>,
    /// запросы за ним — в очереди.</item>
    /// <item>Очередь сбрасывается (текущий и ждущие запросы закрываются, их ожидания завершаются) при включении и
    /// выключении компонента и при смене бойца.</item>
    /// </list>
    /// Выделение целью — отдельная ось (<see cref="TargetView"/>)
    /// </summary>
    public class EnemyPawnView : DataStorageView<PawnShowData>
    {
        [SerializeField, StateSwitcher(typeof(EnemyPawnState))]
        private UIStateSwitcher stateSwitcher;

        private EnemyPawnState _state = EnemyPawnState.Hidden;

        /// <summary>
        /// Пешка показана на поле — при повторном включении не прячется
        /// </summary>
        private bool _appeared;

        /// <summary>
        /// Запрос состояния: что выставить и ожидание его выполнения
        /// </summary>
        private sealed class Request
        {
            public EnemyPawnState State;

            /// <summary>
            /// Показ применения (запрос Attack); у прочих запросов — <c>null</c>
            /// </summary>
            public AbilityShow Show;

            /// <summary>
            /// Удерживается: не начинается, пока не отпустят
            /// </summary>
            public bool Held;

            public readonly UniTaskCompletionSource Done = new();
        }

        /// <summary>
        /// Запросы, ждущие конца текущего состояния
        /// </summary>
        private readonly List<Request> _queue = new();

        /// <summary>
        /// Текущий запрос — ждёт <see cref="CompleteAnimation"/>; нет (пешка стоит в Idle или Hidden) — <c>null</c>
        /// </summary>
        private Request _playing;

        /// <summary>
        /// Идёт разбор очереди: запросы, пришедшие из продолжений завершённых, разберёт он же
        /// </summary>
        private bool _advancing;

        /// <summary>
        /// Владелец отложенной сверки покоя — отдельный от отложенного <see cref="CompleteAnimation"/>
        /// (у владельца в очереди конца кадра одно действие)
        /// </summary>
        private readonly object _restCheck = new();

        protected override void OnEnable()
        {
            // Включение компонента начинает с чистой очереди
            ResetQueue();
            base.OnEnable();
        }

        protected override void Init()
        {
            base.Init();
            if (Data == null)
                return;

            BattleShowBus.OnShowCreated += OnShowCreated;
            BattleShowBus.OnTargetShown += OnTargetShown;
            BattleShowBus.OnShownChanged += RequestRestCheck;
            // Начальное состояние — запрос, как любой: ждёт CompleteAnimation
            _queue.Add(new Request { State = _appeared ? RestState() : EnemyPawnState.Hidden });
            Advance();
        }

        protected override void DeInit()
        {
            BattleShowBus.OnShowCreated -= OnShowCreated;
            BattleShowBus.OnTargetShown -= OnTargetShown;
            BattleShowBus.OnShownChanged -= RequestRestCheck;
            ResetQueue();
            base.DeInit();
        }

        protected override void OnDataUpdated()
        {
        }

        /// <summary>
        /// Появление на поле (добавление пешки: сборка боя, загрузка, призыв)
        /// </summary>
        /// <param name="hold">Удержать: появление встаёт в очередь сразу, а начинается после <see cref="ReleaseAppear"/>;
        /// запросы, пришедшие после, ждут за ним</param>
        /// <returns>Завершается по концу анимации появления</returns>
        public UniTask Appear(bool hold = false)
        {
            if (Data == null || !isActiveAndEnabled)
                return UniTask.CompletedTask;

            if (!hold)
                _appeared = true;
            var appear = Enqueue(new Request { State = EnemyPawnState.Appear, Held = hold });
            CatchUpAttack();
            return appear;
        }

        /// <summary>
        /// Догнать своё применение, которое прошло до появления пешки: его показ ещё не начат — запрос <c>Attack</c> за
        /// уже стоящими. Он уже в очереди или идёт — ничего
        /// </summary>
        private void CatchUpAttack()
        {
            var show = BattleShowBus.GetShow(Data.Pawn);
            if (show is { IsStarted: false, IsClosed: false } && !_queue.Exists(request => request.Show == show))
                Enqueue(new Request { State = EnemyPawnState.Attack, Show = show }).Forget(Debug.LogException);
        }

        /// <summary>
        /// Отпустить удерживаемое появление: очередь дойдёт до него — начнётся. Удерживаемого нет — ничего
        /// </summary>
        public void ReleaseAppear()
        {
            var released = false;
            foreach (var request in _queue)
            {
                if (!request.Held)
                    continue;
                request.Held = false;
                released = true;
            }

            if (!released)
                return;
            _appeared = true;
            if (_playing == null && !_advancing)
                Advance();
        }

        /// <summary>
        /// Запросить состояние анимации: в очередь за текущим состоянием, нет его — сразу. Пешка выключена или без бойца —
        /// ничего
        /// </summary>
        /// <returns>Завершается по <see cref="CompleteAnimation"/> этого состояния или при сбросе очереди</returns>
        public UniTask Play(EnemyPawnState state) =>
            Data == null || !isActiveAndEnabled ? UniTask.CompletedTask : Enqueue(new Request { State = state });

        private UniTask Enqueue(Request request)
        {
            _queue.Add(request);
            if (_playing == null && !_advancing)
                Advance();
            return request.Done.Task;
        }

        /// <summary>
        /// Анимация текущего состояния закончилась — для хэндлеров слоя состояния. Текущий запрос закрывается и
        /// открывается следующий; очередь пуста — после Disappear в Hidden, после прочих разовых состояний в состояние
        /// покоя (<see cref="RestState"/>: Idle или Knockout; тоже ждут этого вызова), после Idle, Hidden или Knockout —
        /// пешка остаётся в нём. Выполняется в конце кадра: вызов из включения слоя не переключает
        /// свитчер внутри его переключения. Текущего запроса нет — ничего
        /// </summary>
        public void CompleteAnimation()
        {
            var playing = _playing;
            if (playing == null)
                return;

            TimeController.Accumulate(() =>
            {
                // Пока ждали конца кадра, запрос уже закрыт (сброс очереди)
                if (_playing != playing)
                    return;

                _playing = null;
                DropClosedAttacks();
                // Очередь пуста: после ухода — в Hidden, после прочих разовых — в покой (Idle или Knockout; оба —
                // запросы, ждут CompleteAnimation); после Idle, Hidden или Knockout — остаётся в нём
                if (_queue.Count == 0 && !IsRest(playing.State) && playing.State != EnemyPawnState.Hidden)
                    _queue.Add(new Request
                    {
                        State = playing.State == EnemyPawnState.Disappear ? EnemyPawnState.Hidden : RestState()
                    });
                Advance();
                playing.Done.TrySetResult();
            }, this);
        }

        /// <summary>
        /// Снять ждущие атаки, чей показ уже закрыт: новое применение показало их итог, играть их поздно
        /// </summary>
        private void DropClosedAttacks()
        {
            foreach (var request in _queue.FindAll(request => request.Show is { IsClosed: true }))
            {
                _queue.Remove(request);
                request.Done.TrySetResult();
            }
        }

        /// <summary>
        /// Открыть следующий запрос очереди: состояние выставляется и ждёт <see cref="CompleteAnimation"/>. Следующий
        /// удерживается — очередь стоит
        /// </summary>
        private void Advance()
        {
            if (_playing != null || _queue.Count == 0 || _queue[0].Held)
                return;
            _advancing = true;
            try
            {
                var request = _queue[0];
                _queue.RemoveAt(0);
                // То же состояние подряд (удар за ударом) — слой включается заново
                if (request.State == _state)
                    stateSwitcher.Set(-1);
                _playing = request;
                SetState(request.State);
                // Атака дошла до анимации — шина запускает хореографию удара
                if (request.Show != null)
                    BattleShowBus.StartAttack(request.Show);
            }
            finally
            {
                _advancing = false;
            }
        }

        private void OnShowCreated(AbilityShow show)
        {
            if (show.Caster == Data.Pawn)
                Enqueue(new Request { State = EnemyPawnState.Attack, Show = show }).Forget(Debug.LogException);
        }

        private void OnTargetShown(AbilityShow show, AbilityShowTarget target)
        {
            if (target.Pawn != Data.Pawn)
                return;
            var state = target.Outcome switch
            {
                // Удар добил — нокаут вместо реакции на урон
                HitOutcome.Damage when IsKnockedOut() => EnemyPawnState.Knockout,
                HitOutcome.Damage => EnemyPawnState.Damaged,
                HitOutcome.Heal => EnemyPawnState.Healed,
                HitOutcome.Resist => EnemyPawnState.Resisted,
                HitOutcome.Affected => EnemyPawnState.Affected,
                HitOutcome.Dodge => EnemyPawnState.Dodge,
                _ => EnemyPawnState.NoDamage,
            };
            // Своя способность по себе — без реакции: применение уже показано атакой. Добила себя — нокаут
            if (show.Caster == target.Pawn && state != EnemyPawnState.Knockout)
                return;
            Play(state).Forget(Debug.LogException);
        }

        /// <summary>
        /// Сверка покоя — в конце кадра: одна на все события кадра
        /// </summary>
        private void RequestRestCheck() => TimeController.Accumulate(CheckRest, _restCheck);

        /// <summary>
        /// Пешка в покое (стоит или ждёт конца Idle / Knockout, очередь пуста) не в том покое — запрос нужного
        /// (<see cref="RestState"/>). Скрытая пешка — ничего
        /// </summary>
        private void CheckRest()
        {
            if (Data == null || !isActiveAndEnabled || _queue.Count > 0)
                return;
            if (!IsRest(_state))
                return;
            var rest = RestState();
            if (rest != _state)
                Enqueue(new Request { State = rest }).Forget(Debug.LogException);
        }

        /// <summary>
        /// Боец в нокауте на экране: удар, который его положил, уже показан
        /// </summary>
        private bool IsKnockedOut() => BattleShowBus.GetShownHealth(Data.Pawn) <= 0;

        /// <summary>
        /// Состояние покоя по здоровью на экране: боец в нокауте — Knockout, иначе Idle
        /// </summary>
        private EnemyPawnState RestState() => IsKnockedOut() ? EnemyPawnState.Knockout : EnemyPawnState.Idle;

        private static bool IsRest(EnemyPawnState state) => state is EnemyPawnState.Idle or EnemyPawnState.Knockout;

        /// <summary>
        /// Сбросить очередь: отложенное завершение снимается, текущий и ждущие запросы закрываются. Показ, чья атака не
        /// началась, закрывается: анимации не будет
        /// </summary>
        private void ResetQueue()
        {
            TimeController.RemoveCall(this);
            TimeController.RemoveCall(_restCheck);
            var closed = new List<Request>(_queue);
            if (_playing != null)
                closed.Insert(0, _playing);
            _playing = null;
            _queue.Clear();
            foreach (var request in closed)
            {
                if (request.Show is { IsStarted: false })
                    BattleShowBus.Finish(request.Show);
                request.Done.TrySetResult();
            }
        }

        private void SetState(EnemyPawnState state)
        {
            _state = state;
            stateSwitcher.Set(state);
        }
    }
}
