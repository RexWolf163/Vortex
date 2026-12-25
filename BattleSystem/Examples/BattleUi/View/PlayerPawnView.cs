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
    /// Анимации пешки игрока — ось состояний <see cref="PlayerPawnState"/> на свитчере. Зеркало
    /// <see cref="EnemyPawnView"/>; отличие — пешка живёт в пуле стороны игрока (<see cref="BattleFieldPlayerView"/>):
    /// включается при показе (ходящий — в Slot 1, цель удара — в свободный слот) и выключается при уходе в пул.
    /// <list type="bullet">
    /// <item>Своё применение (<see cref="BattleShowBus.OnShowCreated"/>) — запрос <c>Attack</c> с показом. Когда очередь
    /// доходит до него, шина показа получает начало атаки (<see cref="BattleShowBus.StartAttack"/>) — по нему запускается
    /// хореография удара. Применение прошло, пока пешка была выключена (в пуле) или ещё не создана, — она догоняет его
    /// при появлении (<see cref="Appear"/>): запрос <c>Attack</c> встаёт за появлением. Показ закрыт раньше, чем до него
    /// дошла очередь, — его запрос снимается.</item>
    /// <item>Удар по себе (<see cref="BattleShowBus.OnTargetShown"/>) — реакция по исходу: урон — <c>Damaged</c>, без
    /// урона — <c>NoDamage</c>, лечение — <c>Healed</c>, повышение сопротивления — <c>Resisted</c>, эффект без
    /// своего типа (бафф, дебафф) — <c>Affected</c>, уворот — <c>Dodge</c>. Урон, после которого здоровья не осталось, —
    /// <c>Knockout</c> вместо <c>Damaged</c>. Своя способность по себе реакции не даёт — кроме <c>Knockout</c>.</item>
    /// <item>Нокаут — состояние покоя, как Idle: пока здоровья нет, после разовых состояний пешка возвращается в
    /// Knockout, а не в Idle, и остаётся в нём; поднятый боец (лечение из нокаута) после реакции уходит в свой покой.</item>
    /// <item>Пешка, выведенная целью удара (<see cref="SetTargetRole"/>), ждёт в покое <c>Ready</c> — и после
    /// появления, и после реакций; стала ходящей — роль снимается. Роль сбрасывается при включении пешки.</item>
    /// <item>Пешка, делающая ход, стоит в покое <c>Active</c>; ход перешёл к другому бойцу — покой Idle. Порядок:
    /// Knockout, Ready, Active, Idle.</item>
    /// <item>Покой — по здоровью на экране (<see cref="BattleShowBus.GetShownHealth"/>): пешка не ложится и не встаёт
    /// раньше удара. Сверка — в конце кадра по <see cref="BattleShowBus.OnShownChanged"/> и смене роли, если пешка в
    /// покое. Скрытая пешка — ничего.</item>
    /// <item><see cref="Play"/> — запрос в очередь: идёт состояние — запрос ждёт, иначе выполняется сразу. Любое
    /// запрошенное состояние, в том числе длительное (Hidden, Idle), ждёт <see cref="CompleteAnimation"/> (его зовут
    /// хэндлеры слоя состояния) — это минимальная длительность анимации. Вызов закрывает текущий запрос и открывает
    /// следующий.</item>
    /// <item>Очередь пуста: после Disappear — Hidden (пешка ушла с поля), после прочих разовых состояний — возврат в
    /// покой; оба тоже ждут <see cref="CompleteAnimation"/> (минимальная длительность покоя между действиями). После
    /// покоя он сверяется ещё раз: сменился, пока прежний ждал в очереди, — переход в новый; тот же покой или Hidden —
    /// пешка остаётся в нём без ожидания, новый запрос выполняется сразу.</item>
    /// <item>То же состояние подряд проигрывается заново.</item>
    /// <item>Удерживаемый запрос (<see cref="Appear"/> с <c>hold</c>) стоит в очереди, но не начинается, пока его не
    /// отпустят (<see cref="ReleaseAppear"/>): очередь на нём останавливается, запросы за ним ждут. Так появление при
    /// сборке боя занимает место в очереди сразу, а играет после стартовой паузы стороны.</item>
    /// <item>Начальное состояние при включении — всегда Hidden (пешка приходит из пула): тоже запрос, ждёт
    /// <see cref="CompleteAnimation"/>, запросы за ним — в очереди. Появление (<see cref="Appear"/>) запрашивает сторона
    /// игрока при каждом показе пешки, уход (<c>Disappear</c>) — в начале паузы перед уходом в пул.</item>
    /// <item>Очередь сбрасывается (текущий и ждущие запросы закрываются, их ожидания завершаются) при включении и
    /// выключении компонента и при смене бойца.</item>
    /// </list>
    /// Выделение целью — отдельная ось (<see cref="TargetView"/>)
    /// </summary>
    public class PlayerPawnView : DataStorageView<PawnShowData>
    {
        [SerializeField, StateSwitcher(typeof(PlayerPawnState))]
        private UIStateSwitcher stateSwitcher;

        private PlayerPawnState _state = PlayerPawnState.Hidden;

        /// <summary>
        /// Запрос состояния: что выставить и ожидание его выполнения
        /// </summary>
        private sealed class Request
        {
            public PlayerPawnState State;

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
        /// Текущий запрос — ждёт <see cref="CompleteAnimation"/>; нет (пешка стоит в покое или Hidden) — <c>null</c>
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

        /// <summary>
        /// Пешка выведена целью удара: покой — Ready, а не Active / Idle (<see cref="SetTargetRole"/>)
        /// </summary>
        private bool _asTarget;

        protected override void OnEnable()
        {
            // Включение компонента начинает с чистой очереди и без роли цели
            _asTarget = false;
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
            // Начальное состояние — запрос, как любой: ждёт CompleteAnimation. Пешка приходит из пула — скрытой
            _queue.Add(new Request { State = PlayerPawnState.Hidden });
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
        /// Появление на поле — при каждом показе пешки стороной игрока
        /// </summary>
        /// <param name="hold">Удержать: появление встаёт в очередь сразу, а начинается после <see cref="ReleaseAppear"/>;
        /// запросы, пришедшие после, ждут за ним</param>
        /// <returns>Завершается по концу анимации появления</returns>
        public UniTask Appear(bool hold = false)
        {
            if (Data == null || !isActiveAndEnabled)
                return UniTask.CompletedTask;

            var appear = Enqueue(new Request { State = PlayerPawnState.Appear, Held = hold });
            QueueAttack();
            return appear;
        }

        /// <summary>
        /// Поставить атаку своего применения, показ которого ещё не начат, — запрос <c>Attack</c> за уже стоящими. Он уже
        /// в очереди или идёт — ничего: о применении пешка узнаёт и при появлении, и событием, а поднятая из пула самим
        /// применением — обоими путями сразу
        /// </summary>
        private void QueueAttack()
        {
            var show = BattleShowBus.GetShow(Data.Pawn);
            if (show is { IsStarted: false, IsClosed: false } && !_queue.Exists(request => request.Show == show))
                Enqueue(new Request { State = PlayerPawnState.Attack, Show = show }).Forget(Debug.LogException);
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

            if (released && _playing == null && !_advancing)
                Advance();
        }

        /// <summary>
        /// Роль цели удара: покой пешки — Ready (цель) или свой (ходящая — Active, иначе Idle). Сторона игрока задаёт её при
        /// выводе пешки целью и при постановке ходящей. Роль сменилась — в конце кадра покой сверяется
        /// (<see cref="CheckRest"/>): пешка, стоящая в покое, переходит в новый
        /// </summary>
        public void SetTargetRole(bool asTarget)
        {
            if (_asTarget == asTarget)
                return;
            _asTarget = asTarget;
            RequestRestCheck();
        }

        /// <summary>
        /// Запросить состояние анимации: в очередь за текущим состоянием, нет его — сразу. Пешка выключена или без бойца —
        /// ничего
        /// </summary>
        /// <returns>Завершается по <see cref="CompleteAnimation"/> этого состояния или при сбросе очереди</returns>
        public UniTask Play(PlayerPawnState state) =>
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
        /// покоя (<see cref="RestState"/>: Idle, Active, Ready или Knockout; тоже ждут этого вызова), после покоя — в
        /// новый, если он сменился; тот же покой или Hidden — пешка остаётся в нём. Выполняется в конце кадра: вызов из
        /// включения слоя не переключает свитчер внутри его переключения. Текущего запроса нет — ничего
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
                // Очередь пуста: после ухода — в Hidden, после прочих — в покой (Idle, Active, Ready или Knockout; все —
                // запросы, ждут CompleteAnimation); уже в нужном покое или в Hidden — остаётся. После покоя сверка
                // нужна тоже: пока он ждал в очереди, ход мог смениться, а CheckRest при непустой очереди не решает
                if (_queue.Count == 0 && playing.State != PlayerPawnState.Hidden)
                {
                    var next = playing.State == PlayerPawnState.Disappear ? PlayerPawnState.Hidden : RestState();
                    if (next != playing.State)
                        _queue.Add(new Request { State = next });
                }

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
                QueueAttack();
        }

        private void OnTargetShown(AbilityShow show, AbilityShowTarget target)
        {
            if (target.Pawn != Data.Pawn)
                return;
            var state = target.Outcome switch
            {
                // Удар добил — нокаут вместо реакции на урон
                HitOutcome.Damage when IsKnockedOut() => PlayerPawnState.Knockout,
                HitOutcome.Damage => PlayerPawnState.Damaged,
                HitOutcome.Heal => PlayerPawnState.Healed,
                HitOutcome.Resist => PlayerPawnState.Resisted,
                HitOutcome.Affected => PlayerPawnState.Affected,
                HitOutcome.Dodge => PlayerPawnState.Dodge,
                _ => PlayerPawnState.NoDamage,
            };
            // Своя способность по себе — без реакции: применение уже показано атакой. Добила себя — нокаут
            if (show.Caster == target.Pawn && state != PlayerPawnState.Knockout)
                return;
            Play(state).Forget(Debug.LogException);
        }

        /// <summary>
        /// Сверка покоя — в конце кадра: одна на все события кадра
        /// </summary>
        private void RequestRestCheck() => TimeController.Accumulate(CheckRest, _restCheck);

        /// <summary>
        /// Пешка в покое (стоит или ждёт конца покоя, очередь пуста) не в том покое — запрос нужного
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
        /// Состояние покоя по здоровью на экране, роли и ходу: боец в нокауте — Knockout, пешка-цель — Ready, на экране
        /// её ход — Active, иначе Idle
        /// </summary>
        private PlayerPawnState RestState()
        {
            if (IsKnockedOut())
                return PlayerPawnState.Knockout;
            if (_asTarget)
                return PlayerPawnState.Ready;
            return BattleShowBus.ShownMover == Data.Pawn ? PlayerPawnState.Active : PlayerPawnState.Idle;
        }

        /// <summary>
        /// Состояние покоя: Idle, Active, Ready или Knockout
        /// </summary>
        private static bool IsRest(PlayerPawnState state) =>
            state is PlayerPawnState.Idle or PlayerPawnState.Active or PlayerPawnState.Ready or PlayerPawnState.Knockout;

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

        private void SetState(PlayerPawnState state)
        {
            _state = state;
            stateSwitcher.Set(state);
        }
    }
}
