using System.Collections.Generic;
using System.Linq;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Core.Extensions.ReactiveValues;
using BattleState = Vortex.BattleSystem.Examples.Battle.Model.Enums.BattleState;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Initiative
{
    /// <summary>
    /// Лента ходов: карточки прошедших ходов, ходящего и следующих ходов подряд, центровка на ходящем.
    /// <list type="bullet">
    /// <item>Карточка — один ход одного бойца. Новые карточки встают на позицию сразу, остальные едут к новой позиции
    /// сами (<see cref="FighterInitiativeCard"/>).</item>
    /// <item>Позиция — номер относительно ходящего (ходящий — 0); точка позиции — <see cref="points"/> со сдвигом
    /// <see cref="centerPoint"/>. Карточек слева и справа от ходящего — не больше, чем точек.</item>
    /// <item>Прошедшие ходы и ходящий — ходы на экране (<see cref="BattleShowBus.ShownTurns"/>), следующие — прогноз
    /// (<see cref="BattleBus.GetTurnForecast"/>). Прогноз берётся, когда ход дошёл до экрана, показ кончился или
    /// пересчитаны предрасчёты способностей; пока идёт показ, лента прежняя.</item>
    /// <item>Павший уходит из следующих ходов: его карточка переходит в «Нокаут», доигрывает его и удаляет себя. Карточка
    /// прошедшего хода и ходящего остаётся.</item>
    /// <item>Боя нет — лента пуста. Карточки переиспользуются.</item>
    /// </list>
    /// </summary>
    public class FighterInitiativePool : MonoBehaviour
    {
        [SerializeField] private FighterInitiativeCard cardPrefab;

        /// <summary>
        /// Родитель карточек
        /// </summary>
        [SerializeField] private Transform container;

        /// <summary>
        /// Точки позиций ленты слева направо
        /// </summary>
        [SerializeField] private Transform[] points = new Transform[0];

        /// <summary>
        /// Номер точки ходящего в <see cref="points"/>
        /// </summary>
        [SerializeField, Min(0)] private int centerPoint;

        /// <summary>
        /// Карточка ленты: чей ход и её реактивная позиция
        /// </summary>
        private sealed class Slot
        {
            public ExamplePawn Pawn;
            public IntData Position;
            public FighterInitiativeCard Card;
        }

        private readonly object _key = new();

        /// <summary>
        /// Карточки в порядке ленты: прошедшие ходы, ходящий, следующие
        /// </summary>
        private readonly List<Slot> _slots = new();

        /// <summary>
        /// Сколько первых карточек — ходы на экране: прошедшие и ходящий
        /// </summary>
        private int _shownCount;

        /// <summary>
        /// Сколько ходов боя уже разобрано в карточки, в том числе ушедших за край ленты
        /// </summary>
        private int _syncedTurns;

        /// <summary>
        /// Карточки павших, которых в ленте уже нет: доигрывают нокаут на своём месте
        /// </summary>
        private readonly List<FighterInitiativeCard> _leaving = new();

        private readonly Stack<FighterInitiativeCard> _free = new();

        private void OnEnable()
        {
            BattleShowBus.OnTurnShown += OnTurnShown;
            BattleShowBus.IsShowing.OnUpdate += OnShowing;
            AbilityLogicsBus.OnForecastsUpdated += OnForecastsUpdated;
            BattleBus.OnStateChanged += OnStateChanged;
            Sync();
        }

        private void OnDisable()
        {
            BattleShowBus.OnTurnShown -= OnTurnShown;
            BattleShowBus.IsShowing.OnUpdate -= OnShowing;
            AbilityLogicsBus.OnForecastsUpdated -= OnForecastsUpdated;
            BattleBus.OnStateChanged -= OnStateChanged;
            Clear();
        }

        private void OnTurnShown(ExamplePawn mover, TurnKind kind) => Sync();

        private void OnShowing(bool isShowing) => Sync();

        private void OnForecastsUpdated(ExamplePawn pawn) => Sync();

        private void OnStateChanged(BattleState previous, BattleState next)
        {
            if (next is BattleState.Off or BattleState.Loading)
                Clear();
        }

        /// <summary>
        /// Сверка ленты с ходами: начавшийся ход забирает карточку из следующих, остаток следующих сверяется с прогнозом
        /// </summary>
        private void Sync()
        {
            if (BattleShowBus.IsShowing || BattleBus.Data.State != BattleState.Battle)
                return;

            var upcoming = _slots.GetRange(_shownCount, _slots.Count - _shownCount);
            _slots.RemoveRange(_shownCount, _slots.Count - _shownCount);

            // Лента включена посреди боя — ходы, которым в ней уже не хватит места, не разбираются
            var turns = BattleShowBus.ShownTurns;
            for (var i = Mathf.Max(_syncedTurns, turns.Count - centerPoint - 1); i < turns.Count; i++)
                _slots.Add(Take(upcoming, turns[i]));
            _syncedTurns = turns.Count;
            for (; _slots.Count > centerPoint + 1; _slots.RemoveAt(0))
                Release(_slots[0].Card);
            _shownCount = _slots.Count;

            foreach (var pawn in BattleBus.GetTurnForecast(points.Length - centerPoint - 1))
                _slots.Add(Take(upcoming, pawn));

            foreach (var slot in upcoming)
                Leave(slot.Card);
            foreach (var card in _leaving.Where(card => !card.IsKnockout).ToList())
                Release(card);
            Relayout();
        }

        /// <summary>
        /// Ближайшая карточка бойца из следующих ходов; нет её — новая запись, карточка появится при раскладке
        /// </summary>
        private Slot Take(List<Slot> upcoming, ExamplePawn pawn)
        {
            var index = upcoming.FindIndex(slot => slot.Pawn == pawn);
            if (index < 0)
                return new Slot { Pawn = pawn, Position = new IntData(0, _key) };
            var taken = upcoming[index];
            upcoming.RemoveAt(index);
            return taken;
        }

        /// <summary>
        /// Позиции относительно ходящего; новые карточки создаются уже на своей позиции. Ни один ход ещё не начался —
        /// ленту открывает первый следующий ход справа от центра
        /// </summary>
        private void Relayout()
        {
            var active = _shownCount - 1;
            for (var i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                slot.Position.Set(i - active, _key);
                if (slot.Card == null)
                {
                    slot.Card = _free.Count > 0 ? _free.Pop() : Instantiate(cardPrefab, container);
                    slot.Card.Bind(slot.Pawn, slot.Position, PointOf, points[centerPoint], RemoveCard);
                }

                slot.Card.SetTurn(i < active, i == active);
            }
        }

        /// <summary>
        /// Карточки в ленте больше нет: павший доигрывает нокаут, остальные уходят сразу
        /// </summary>
        private void Leave(FighterInitiativeCard card)
        {
            if (card.IsKnockout)
                _leaving.Add(card);
            else
                Release(card);
        }

        /// <summary>
        /// Удаление карточки по её просьбе: соседи съезжают на освободившееся место
        /// </summary>
        private void RemoveCard(FighterInitiativeCard card)
        {
            var index = _slots.FindIndex(slot => slot.Card == card);
            if (index >= 0)
                _slots.RemoveAt(index);
            Release(card);
            Relayout();
        }

        private void Release(FighterInitiativeCard card)
        {
            _leaving.Remove(card);
            card.Unbind();
            _free.Push(card);
        }

        private void Clear()
        {
            foreach (var slot in _slots)
                Release(slot.Card);
            foreach (var card in _leaving.ToList())
                Release(card);
            _slots.Clear();
            _shownCount = 0;
            _syncedTurns = 0;
        }

        /// <summary>
        /// Точка позиции: точка списка со сдвигом от точки ходящего
        /// </summary>
        private Vector3 PointOf(int position) => points[centerPoint + position].position;
    }
}
