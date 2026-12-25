using System;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Core.System.Abstractions;
using BattleState = Vortex.BattleSystem.Examples.Battle.Model.Enums.BattleState;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Fighters
{
    /// <summary>
    /// Хранилище бойца, чей ход на экране (<see cref="BattleShowBus.ShownMover"/>), для представлений
    /// <see cref="PawnShowData"/>. Меняется, когда ход дошёл до экрана и когда сменился этап боя; нет боя — <c>null</c>.
    /// С <see cref="rememberLast"/> противники не показываются: в их ход остаётся последний ходивший боец игрока
    /// </summary>
    public class ActiveFighterHandler : MonoBehaviour, IDataStorage
    {
        /// <summary>
        /// Показывать только бойцов игрока: в ход противника — последнего ходившего, а пока никто из них не ходил —
        /// первого в составе
        /// </summary>
        [SerializeField] private bool rememberLast;

        public event Action OnUpdateLink;

        private PawnShowData _shown;

        public T GetData<T>() where T : class => _shown as T;

        private void OnEnable()
        {
            BattleShowBus.OnTurnShown += OnTurnShown;
            BattleBus.OnStateChanged += OnStateChanged;
            Refresh();
        }

        private void OnDisable()
        {
            BattleShowBus.OnTurnShown -= OnTurnShown;
            BattleBus.OnStateChanged -= OnStateChanged;
            Show(null);
        }

        private void OnTurnShown(ExamplePawn mover, TurnKind kind) => Refresh();

        private void OnStateChanged(BattleState previous, BattleState next) => Refresh();

        private void Refresh()
        {
            if (BattleBus.Data.State is BattleState.Off or BattleState.Loading)
                Show(null);
            else
                Show(rememberLast ? BattleShowBus.GetLastMover(BattleSides.Player) : BattleShowBus.ShownMover);
        }

        private void Show(ExamplePawn pawn)
        {
            if (pawn == _shown?.Pawn)
                return;
            _shown = pawn == null ? null : new PawnShowData(pawn);
            OnUpdateLink?.Invoke();
        }
    }
}
