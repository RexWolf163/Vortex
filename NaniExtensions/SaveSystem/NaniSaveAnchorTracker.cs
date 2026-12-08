using System;
using Naninovel;
using UnityEngine;
using Vortex.NaniExtensions.Core;
using Vortex.Sdk.Core.GameCore;

namespace Vortex.NaniExtensions.SaveSystem
{
    /// <summary>
    /// Память последней начатой команды плеера — для якоря реплики при сохранении: пока Naninovel ждёт ввод, плеер
    /// уже стоит на следующей команде, поэтому текущая команда якорем не годится.
    /// </summary>
    /// <remarks>
    /// Запомненное годно, только если с тех пор не сменились сценарий, глубина стека <c>@gosub</c> и эпоха сессии
    /// (иначе — после <c>@return</c> или в новой сессии — якоря нет). Значение заменяется целиком. Откат Naninovel
    /// сбрасывает память. Транзиентные сценарии выбора события не поднимают.
    /// </remarks>
    internal static class NaniSaveAnchorTracker
    {
        private sealed class Entry
        {
            public readonly PlaybackSpot Spot;
            public readonly int GosubDepth;
            public readonly int Epoch;

            public Entry(PlaybackSpot spot, int gosubDepth, int epoch)
            {
                Spot = spot;
                GosubDepth = gosubDepth;
                Epoch = epoch;
            }
        }

        private static Entry _last;
        private static IScriptPlayer _player;
        private static IStateManager _stateManager;

        [RuntimeInitializeOnLoadMethod]
        private static void Init()
        {
            GameController.OnGameStateChanged -= OnGameStateChanged;
            GameController.OnGameStateChanged += OnGameStateChanged;
        }

        // Подписчики смены состояния не изолированы — исключение здесь не должно сорвать переход
        private static void OnGameStateChanged()
        {
            if (GameController.GetState() != GameStates.Play)
                return;
            try
            {
                Subscribe();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private static void Subscribe()
        {
            var player = NaniWrapper.ScriptPlayer;
            if (!ReferenceEquals(player, _player) && _player != null)
                _player.OnCommandExecutionStart -= Remember;
            _player = player;
            _player.OnCommandExecutionStart -= Remember;
            _player.OnCommandExecutionStart += Remember;

            var stateManager = NaniWrapper.StateManager;
            if (!ReferenceEquals(stateManager, _stateManager) && _stateManager != null)
                _stateManager.OnRollbackStarted -= Forget;
            _stateManager = stateManager;
            _stateManager.OnRollbackStarted -= Forget;
            _stateManager.OnRollbackStarted += Forget;
        }

        private static void Remember(Command command) =>
            _last = new Entry(command.PlaybackSpot, NaniWrapper.ScriptPlayer.GosubReturnSpots.Count,
                NaniWrapper.SessionEpoch);

        private static void Forget() => _last = null;

        /// <summary>
        /// Место последней начатой команды, если оно свежее: тот же сценарий, что играет, та же глубина стека
        /// <c>@gosub</c>, та же эпоха сессии
        /// </summary>
        internal static bool TryGetFresh(out PlaybackSpot spot)
        {
            spot = PlaybackSpot.Invalid;
            var last = _last;
            var player = NaniWrapper.ScriptPlayer;
            var played = player.PlayedScript;
            if (last == null || played == null
                             || !string.Equals(last.Spot.ScriptPath, played.Path, StringComparison.OrdinalIgnoreCase)
                             || last.GosubDepth != player.GosubReturnSpots.Count
                             || last.Epoch != NaniWrapper.SessionEpoch)
                return false;
            spot = last.Spot;
            return true;
        }
    }
}
