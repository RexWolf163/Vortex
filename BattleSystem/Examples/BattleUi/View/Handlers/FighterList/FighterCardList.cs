using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using UnityEngine;
using UnityEngine.Serialization;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.Pawn.Model;
using BattleState = Vortex.BattleSystem.Examples.Battle.Model.Enums.BattleState;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.FighterList
{
    /// <summary>
    /// Список персонажей боя: карточки (<see cref="FighterCard"/>) в порядке состава, отобранные фильтром
    /// <see cref="filter"/> по стороне относительно игрока; <see cref="hideMode"/> — без ходящего бойца (или без последнего
    /// ходившего из списка).
    /// <list type="bullet">
    /// <item>Ходящий — тот, чей ход на экране (<see cref="BattleShowBus.ShownMover"/>); его карточка — в состоянии
    /// «Активен».</item>
    /// <item>Список сверяется, когда ход дошёл до экрана и когда сменился этап боя; нет боя — пусто. Карточки
    /// переиспользуются.</item>
    /// </list>
    /// </summary>
    public class FighterCardList : MonoBehaviour
    {
        [SerializeField] private FighterCard cardPrefab;

        /// <summary>
        /// Родитель карточек
        /// </summary>
        [SerializeField] private Transform container;

        [SerializeField] private FighterListFilter filter;

        /// <summary>
        /// Какого бойца не показывать: ходящего или (если ходящего в списке нет) последнего ходившего из списка
        /// </summary>
        [SerializeField, FormerlySerializedAs("hideActive")]
        private FighterListHideMode hideMode;

        private readonly Dictionary<ExamplePawn, FighterCard> _cards = new();

        private readonly Stack<FighterCard> _free = new();

        private void OnEnable()
        {
            BattleShowBus.OnTurnShown += OnTurnShown;
            BattleBus.OnStateChanged += OnStateChanged;
            Sync();
        }

        private void OnDisable()
        {
            BattleShowBus.OnTurnShown -= OnTurnShown;
            BattleBus.OnStateChanged -= OnStateChanged;
            foreach (var card in _cards.Values)
                Release(card);
            _cards.Clear();
        }

        private void OnTurnShown(ExamplePawn mover, TurnKind kind) => Sync();

        private void OnStateChanged(BattleState previous, BattleState next) => Sync();

        /// <summary>
        /// Сверка карточек с отбором: лишние убираются, недостающие добавляются, порядок — по составу
        /// </summary>
        private void Sync()
        {
            var shown = GetShown();
            foreach (var pawn in new List<ExamplePawn>(_cards.Keys))
            {
                if (shown.Contains(pawn))
                    continue;
                Release(_cards[pawn]);
                _cards.Remove(pawn);
            }

            foreach (var pawn in shown)
            {
                if (!_cards.TryGetValue(pawn, out var card))
                {
                    card = Acquire(pawn);
                    _cards.Add(pawn, card);
                }

                card.transform.SetAsLastSibling();
                card.SetCurrentTurn(pawn == BattleShowBus.ShownMover);
            }
        }

        private List<ExamplePawn> GetShown()
        {
            var shown = new List<ExamplePawn>();
            if (BattleBus.Data.State is BattleState.Off or BattleState.Loading)
                return shown;
            var hidden = GetHidden();
            foreach (var entry in BattleBus.Data.Index.All)
                if (Passes(entry.Side) && entry.Pawn != hidden)
                    shown.Add(entry.Pawn);
            return shown;
        }

        private ExamplePawn GetHidden() => hideMode switch
        {
            FighterListHideMode.HideActive => BattleShowBus.ShownMover,
            FighterListHideMode.HideLastActive => filter switch
            {
                FighterListFilter.Enemies => BattleShowBus.GetLastMover(BattleSides.Enemy),
                FighterListFilter.Allies => BattleShowBus.GetLastMover(BattleSides.Player),
                _ => BattleShowBus.ShownMover
            },
            _ => null
        };

        private bool Passes(int side) => filter switch
        {
            FighterListFilter.Enemies => side == BattleSides.Enemy,
            FighterListFilter.Allies => side == BattleSides.Player,
            _ => true
        };

        private FighterCard Acquire(ExamplePawn pawn)
        {
            var card = _free.Count > 0 ? _free.Pop() : Instantiate(cardPrefab, container);
            card.Bind(pawn);
            return card;
        }

        private void Release(FighterCard card)
        {
            card.Unbind();
            _free.Push(card);
        }
    }
}
