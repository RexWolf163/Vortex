using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using UnityEngine;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.Misc;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.FighterList
{
    /// <summary>
    /// Карточка персонажа в списке (<see cref="FighterCardList"/>). Отдаёт бойца своим представлениям через
    /// <see cref="DataStorage"/> (<see cref="PawnShowData"/>), переключает состояние Активен / Ждёт / Нокаут — нокаут по
    /// здоровью на экране (<see cref="BattleShowBus.GetShownHealth"/>). Нажатий не принимает. Переиспользуется владельцем
    /// </summary>
    public class FighterCard : MonoBehaviour
    {
        [SerializeField, AutoLink] private DataStorage storage;

        [SerializeField, StateSwitcher(typeof(FighterCardState))]
        private UIStateSwitcher stateSwitcher;

        private ExamplePawn _pawn;

        private bool _isActive;

        /// <summary>
        /// Привязка к бойцу: данные уходят представлениям, карточка включается
        /// </summary>
        internal void Bind(ExamplePawn pawn)
        {
            _pawn = pawn;
            _isActive = false;

            storage.SetData(new PawnShowData(pawn));
            gameObject.SetActive(true);

            BattleShowBus.OnShownChanged += RefreshState;
            RefreshState();
        }

        /// <summary>
        /// Отвязка: подписки снимаются, карточка выключается до переиспользования
        /// </summary>
        internal void Unbind()
        {
            BattleShowBus.OnShownChanged -= RefreshState;
            _pawn = null;
            gameObject.SetActive(false);
            storage.SetData(null);
        }

        /// <summary>
        /// Боец карточки ходит сейчас — состояние «Активен»
        /// </summary>
        internal void SetCurrentTurn(bool active)
        {
            if (_isActive == active)
                return;
            _isActive = active;
            RefreshState();
        }

        private void RefreshState()
        {
            var state = BattleShowBus.GetShownHealth(_pawn) <= 0
                ? FighterCardState.Knockout
                : _isActive
                    ? FighterCardState.Active
                    : FighterCardState.Wait;
            stateSwitcher.Set(state);
        }

        private void OnDestroy() => BattleShowBus.OnShownChanged -= RefreshState;
    }
}
