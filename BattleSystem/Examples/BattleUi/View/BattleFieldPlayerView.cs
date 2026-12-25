using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Vortex.BattleSystem.Examples.BattleUi.Controllers;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.Pawn.Model;
using BattleState = Vortex.BattleSystem.Examples.Battle.Model.Enums.BattleState;

namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// Сторона игрока на поле: показывает только тех своих, кого касается происходящее. Остальные ждут в выключенном пуле
    /// (<see cref="pool"/>).
    /// <list type="bullet">
    /// <item>Кому быть на поле, каждый раз вычисляется заново (<see cref="Refresh"/>): чей ход на экране
    /// (<see cref="BattleShowBus.ShownMover"/>), кого касается идущий показ, кого сейчас можно выбрать целью
    /// (<see cref="PlayerChoiceController.IsAllowed"/>) и кого изменит проба
    /// (<see cref="PlayerTrialController.IsAffected"/>). Причин больше нет — пешка играет уход и возвращается в пул;
    /// понадобилась снова до конца ухода — появляется заново на том же месте.</item>
    /// <item>Пока способность запускается или считается новая проба, с поля никто не уходит: кто понадобится, ещё не
    /// известно.</item>
    /// <item>Первый слот — у того, чей ход. В ход противника его держит последняя показанная пешка; цели удара среди неё
    /// нет — место занимает первая цель, сразу, без ожидания ухода: атакующему уже нужно, куда идти. При смене своих
    /// ходящих новый ждёт, пока прежний уйдёт.</item>
    /// <item>Остальные — в свободных слотах со второго.</item>
    /// <item>Анимации ведёт <see cref="PlayerPawnView"/>. Пешке, которую выбирают или бьют, ставится роль цели
    /// (<see cref="PlayerPawnView.SetTargetRole"/>), ходящему — снимается.</item>
    /// <item>Пишет в хаб UI боя, активен ли UI хода игрока (<see cref="BattleUiHub.PlayerTurnUiActive"/>): пока
    /// управление у пешки игрока и она стоит в первом слоте.</item>
    /// </list>
    /// </summary>
    public class BattleFieldPlayerView : BattleFieldSideView
    {
        /// <summary>
        /// Пул пешек: держит их выключенными. Выключается в Awake — пешки под ним не запускают логику включения
        /// </summary>
        [SerializeField] private Transform pool;

        /// <summary>
        /// Слоты стороны игрока; первый (индекс 0) — у ходящего. Слотов не меньше, чем пешек на стороне по настройкам боя
        /// </summary>
        [SerializeField] private BattleSlot[] slots = new BattleSlot[0];

        /// <summary>
        /// Пауза после сборки до показа пешки ходящего, секунды
        /// </summary>
        [SerializeField, Min(0)] private float startDelay;

        /// <summary>
        /// Пешка стороны и её место на поле
        /// </summary>
        private sealed class PawnPlace
        {
            public ExamplePawn Pawn;

            public GameObject Object;

            public PlayerPawnView View;

            /// <summary>Номер слота; в пуле — -1</summary>
            public int Slot = -1;

            /// <summary>Отмена идущего ухода; не уходит — <c>null</c></summary>
            public CancellationTokenSource Leaving;
        }

        /// <summary>Все пешки стороны в порядке отряда</summary>
        private readonly List<PawnPlace> _places = new();

        /// <summary>Сборка окончена, стартовая пауза прошла: места на поле раздаются</summary>
        private bool _isReady;

        protected override int Side => BattleSides.Player;

        protected override IReadOnlyList<BattleSlot> Slots => slots;

        private void Awake() => pool.gameObject.SetActive(false);

        protected override void OnEnable()
        {
            base.OnEnable();
            BattleShowBus.OnTurnShown += OnTurnShown;
            BattleShowBus.IsShowing.OnUpdate += OnShowing;
            PlayerChoiceController.OnChanged += Refresh;
            PlayerTrialController.OnChanged += Refresh;
        }

        protected override void OnDisable()
        {
            BattleShowBus.OnTurnShown -= OnTurnShown;
            BattleShowBus.IsShowing.OnUpdate -= OnShowing;
            PlayerChoiceController.OnChanged -= Refresh;
            PlayerTrialController.OnChanged -= Refresh;
            base.OnDisable();
        }

        public override void BringTargets(AbilityShow show) => Refresh();

        protected override BattleSlot SlotOf(ExamplePawn pawn)
        {
            var place = Find(pawn);
            return place is { Slot: >= 0 } ? slots[place.Slot] : null;
        }

        protected override GameObject CreatePawn(ExamplePawn pawn, int place, GameObject prefab)
        {
            var go = MakePawn(prefab, pool, pawn);
            go.SetActive(false);
            _places.Add(new PawnPlace { Pawn = pawn, Object = go, View = ViewOf<PlayerPawnView>(go) });
            return go;
        }

        protected override async UniTask OnBuilt(CancellationToken token)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(startDelay), cancellationToken: token);
            _isReady = true;
            Refresh();
        }

        protected override void OnCleared()
        {
            _isReady = false;
            foreach (var place in _places)
                StopLeaving(place);
            _places.Clear();
            BattleUiHub.ReleasePlayerTurnUi(this);
        }

        protected override void OnStateChanged(BattleState previous, BattleState next)
        {
            base.OnStateChanged(previous, next);
            RefreshUi();
        }

        private void OnTurnShown(ExamplePawn pawn, TurnKind kind) => Refresh();

        private void OnShowing(bool isShowing) => Refresh();

        /// <summary>
        /// Раздать места заново: лишние уходят, ходящий — в первый слот, остальные нужные — в свободные
        /// </summary>
        private void Refresh()
        {
            if (!_isReady)
                return;
            var show = BattleShowBus.PlayingShow;
            var first = FindFirst(show);
            foreach (var place in _places)
                if (place.Slot >= 0 && place != first && !IsNeeded(place, show))
                    Leave(place);
            if (first != null)
                PutFirst(first, show);
            foreach (var place in _places)
            {
                if (place != first && IsNeeded(place, show))
                    Put(place, place.Slot >= 0 ? place.Slot : FindFreeSlot());
                if (place.Slot >= 0)
                    place.View.SetTargetRole(place.Pawn != BattleShowBus.ShownMover && IsNeeded(place, show));
            }

            RefreshUi();
        }

        /// <summary>
        /// Причина быть на поле, кроме своего хода: пешки касается идущий показ, её можно выбрать целью или её изменит
        /// проба. Запуск способности и новая проба удерживают тех, кто уже стоит
        /// </summary>
        private static bool IsNeeded(PawnPlace place, AbilityShow show)
        {
            if (IsShowTarget(place.Pawn, show) || PlayerChoiceController.IsAllowed(place.Pawn) ||
                PlayerTrialController.IsAffected(place.Pawn))
                return true;
            var isHeld = PlayerChoiceController.IsSent || PlayerTrialController.IsRunning;
            return isHeld && place is { Slot: >= 0, Leaving: null };
        }

        private static bool IsShowTarget(ExamplePawn pawn, AbilityShow show) =>
            show != null && show.Targets.Any(target => target.Pawn == pawn);

        /// <summary>
        /// Кому стоять в первом слоте: ходящему; в ход противника — тому, кто там уже стоит, а если он не цель удара —
        /// первой цели. Некому — <c>null</c>
        /// </summary>
        private PawnPlace FindFirst(AbilityShow show)
        {
            var mover = Find(BattleShowBus.ShownMover);
            if (mover != null)
                return mover;
            var held = _places.Find(place => place.Slot == 0);
            if (show == null || (held != null && IsShowTarget(held.Pawn, show)))
                return held;
            return show.Targets.Select(target => Find(target.Pawn)).FirstOrDefault(place => place != null) ?? held;
        }

        /// <summary>
        /// Поставить пешку в первый слот. Там стоит нужная — она переходит в другой слот; уходящая — при показе сразу
        /// отправляется в пул, иначе новая ждёт конца её ухода
        /// </summary>
        private void PutFirst(PawnPlace first, AbilityShow show)
        {
            var occupant = _places.Find(place => place.Slot == 0);
            if (occupant != null && occupant != first)
            {
                if (IsNeeded(occupant, show))
                    Put(occupant, first.Slot >= 0 ? first.Slot : FindFreeSlot());
                else if (show != null)
                    ToPool(occupant);
                else
                    return;
            }

            Put(first, 0);
        }

        /// <summary>Поставить пешку в слот; пришла из пула или уходила — появляется</summary>
        private void Put(PawnPlace place, int slot)
        {
            var appears = place.Slot < 0 || place.Leaving != null;
            StopLeaving(place);
            if (place.Slot != slot)
            {
                place.Slot = slot;
                PlaceInSlot(place.Object, slots[slot]);
            }

            if (!appears)
                return;
            place.Object.SetActive(true);
            place.View.Appear().Forget(Debug.LogException);
        }

        /// <summary>Отправить пешку с поля: доиграть уход, затем в пул. Уже уходит — ничего</summary>
        private void Leave(PawnPlace place)
        {
            if (place.Leaving != null)
                return;
            place.Leaving = new CancellationTokenSource();
            LeaveAsync(place, place.Leaving.Token).Forget(Debug.LogException);
        }

        private async UniTask LeaveAsync(PawnPlace place, CancellationToken token)
        {
            var leaving = place.View.Play(PlayerPawnState.Disappear);
            if (await leaving.AttachExternalCancellation(token).SuppressCancellationThrow())
                return;
            ToPool(place);
            Refresh();
        }

        private void ToPool(PawnPlace place)
        {
            StopLeaving(place);
            place.Slot = -1;
            place.Object.SetActive(false);
            place.Object.transform.SetParent(pool, false);
        }

        private static void StopLeaving(PawnPlace place)
        {
            if (place.Leaving == null)
                return;
            place.Leaving.Cancel();
            place.Leaving.Dispose();
            place.Leaving = null;
        }

        /// <summary>Свободный слот со второго</summary>
        /// <exception cref="InvalidOperationException">Слотов меньше, чем пешек на стороне</exception>
        private int FindFreeSlot()
        {
            for (var i = 1; i < slots.Length; i++)
                if (!_places.Exists(place => place.Slot == i))
                    return i;
            throw new InvalidOperationException($"На стороне игрока {slots.Length} слотов на {_places.Count} пешек.");
        }

        private PawnPlace Find(ExamplePawn pawn) => _places.Find(place => place.Pawn == pawn);

        private void RefreshUi()
        {
            var turn = BattleBus.CurrentTurn;
            var isActive = _isReady && BattleBus.Data.State == BattleState.Battle && turn.Kind == TurnKind.Control
                           && turn.Pawn == BattleShowBus.ShownMover && Find(turn.Pawn) is { Slot: 0, Leaving: null };
            BattleUiHub.SetPlayerTurnUiActive(this, isActive);
        }
    }
}
