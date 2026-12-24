using System;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Controllers;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Sdk.Core.GameCore;

namespace Vortex.BattleSystem.Examples.Battle.Bootstrap
{
    /// <summary>
    /// Самозапуск боя: сброс состояния боя на старте сессии; регистрация в системе сохранений и подписки на чужие
    /// события — выход игры в «выключено», простой, сбой и признак превью ImpactWave, начало и завершение загрузки
    /// сохранения.
    /// Обработчики передают событие узлам боя и ловят всё: исключение — «Отказ» (в «выключен» — ошибка в лог).
    /// </summary>
    /// <remarks>
    /// Подписки — после сброса подписчиков ImpactWave на старте сессии и до сцены, парой «отписка, подписка». Во время
    /// рассылки событий боя сигналы ждут её конца в очереди машины состояний.
    /// </remarks>
    internal static class BattleSession
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart()
        {
            BattleWatchdog.Stop();
            BattleStateMachine.ResetSession();
            BattleRoster.Instance.Clear();
            BattleSaveable.Instance.ClearDraft();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Connect()
        {
            SaveController.UnRegister(BattleSaveable.Instance);
            SaveController.Register(BattleSaveable.Instance);
            GameController.OnGameStateChanged -= OnGameStateChanged;
            GameController.OnGameStateChanged += OnGameStateChanged;
            ImpactWaveBus.OnBusyChanged -= OnBusyChanged;
            ImpactWaveBus.OnBusyChanged += OnBusyChanged;
            ImpactWaveBus.IsPreview.OnUpdateData -= OnPreviewChanged;
            ImpactWaveBus.IsPreview.OnUpdateData += OnPreviewChanged;
            ImpactWaveBus.OnFaulted -= OnFaulted;
            ImpactWaveBus.OnFaulted += OnFaulted;
            SaveController.OnLoadStart -= OnLoadStart;
            SaveController.OnLoadStart += OnLoadStart;
            SaveController.OnLoadComplete -= OnLoadComplete;
            SaveController.OnLoadComplete += OnLoadComplete;
        }

        private static void OnGameStateChanged() => Handle(nameof(OnGameStateChanged), () =>
        {
            if (GameController.GetState() == GameStates.Off)
                BattleStateMachine.Signal(() => BattleStateMachine.EnterOff(true));
        });

        private static void OnBusyChanged() => Handle(nameof(OnBusyChanged), () =>
        {
            if (ImpactWaveBus.IsBusy)
                return;
            BattleWatchdog.NoteIdle();
            BattleStateMachine.NoteIdle();
            BattleStateMachine.Signal(BattleIdleController.Run);
        });

        private static void OnPreviewChanged() => Handle(nameof(OnPreviewChanged), () =>
        {
            if (!ImpactWaveBus.IsPreview)
                BattleStateMachine.Signal(BattleIdleController.Run);
        });

        private static void OnFaulted() => Handle(nameof(OnFaulted),
            () => BattleFaultController.FailFromImpactWave(ImpactWaveBus.FaultCause));

        private static void OnLoadStart() => Handle(nameof(OnLoadStart), BattleSaveable.Instance.BeginLoad);

        private static void OnLoadComplete() => Handle(nameof(OnLoadComplete),
            () => BattleStateMachine.Signal(BattleSaveable.Instance.ApplyDraft));

        private static void Handle(string handler, Action body)
        {
            try
            {
                body();
            }
            catch (Exception exception)
            {
                BattleFaultController.Fail(BattleFailureSource.BattleException,
                    $"обработчик {handler} боя прерван исключением", exception);
            }
        }
    }
}
