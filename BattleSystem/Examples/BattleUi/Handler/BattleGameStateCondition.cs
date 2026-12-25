using System;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.Core.UIProviderSystem.Model;
using Vortex.Unity.UIProviderSystem.Model;
using BattleState = Vortex.BattleSystem.Examples.Battle.Model.Enums.BattleState;

namespace Vortex.BattleSystem.Examples.BattleUi.Handler
{
    /// <summary>
    /// Условие окна боя: открыто, пока бой есть. Бой, который ждёт в сохранении подтверждения загрузки, окна не открывает:
    /// после загрузки сцена начинается сначала. Перепроверка — по смене этапа боя
    /// </summary>
    [Serializable]
    public class BattleGameStateCondition : UnityUserInterfaceCondition
    {
        protected override void Run()
        {
            BattleBus.OnStateChanged += OnStateChanged;
            RunCallback();
        }

        public override void DeInit() => BattleBus.OnStateChanged -= OnStateChanged;

        private void OnStateChanged(BattleState previous, BattleState next) => RunCallback();

        public override ConditionAnswer Check() =>
            BattleBus.Data.State is BattleState.Off or BattleState.AwaitingConfirmation
                ? ConditionAnswer.Close
                : ConditionAnswer.Open;
    }
}
