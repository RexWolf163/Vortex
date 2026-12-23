using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Core.SaveSystem;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Core.System.ProcessInfo;

namespace Vortex.Sdk.Core.GameCore
{
    public partial class GameController : ISaveable
    {
        /// <summary>
        /// Завершение загрузки: сейв загружен целиком — данные игры и всех остальных участников сохранения
        /// (<see cref="ISaveable"/>). Приходит сразу после перехода в <see cref="GameStates.Play"/>
        /// </summary>
        public static event Action OnLoadGame;

        private const string SaveKey = "GameSave";

        private static readonly ProcessData ProcessData = new(name: SaveKey);

        /// <summary>
        /// Данные игры загружены, сервисы сессии готовы: игра начнётся, когда загрузятся остальные участники сохранения
        /// </summary>
        private static bool _loadReady;

        public string GetSaveId() => SaveKey;

        [RuntimeInitializeOnLoadMethod]
        private static void Init() => SaveController.Register(Instance);

        /// <summary>
        /// Подписка раньше всех (SubsystemRegistration) и на <see cref="SaveController.OnLoaded"/>, который приходит до
        /// <see cref="SaveController.OnLoadComplete"/>: подписчики завершения (например, восстановление боя) должны
        /// застать игру уже в <see cref="GameStates.Play"/>, а <see cref="OnLoadGame"/> — отработавшим
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void InitLoadCompletion()
        {
            _loadReady = false;
            SaveController.OnLoaded -= CompleteLoad;
            SaveController.OnLoaded += CompleteLoad;
        }

        public async UniTask<Dictionary<string, string>> GetSaveData(CancellationToken cancellationToken)
        {
            //Фиксируем тайминги с учётом незавершённого отрезка — до сериализации
            ActualizeTimeData();
            var data = new Dictionary<string, string>() { { "data", Serialize() } };
            await UniTask.Yield();
            return data;
        }

        public ProcessData GetProcessInfo() => ProcessData;

        /// <summary>
        /// Загрузка данных игры. В <see cref="GameStates.Play"/> не переводит: участники сохранения загружаются по
        /// очереди, и остальные могут быть ещё не загружены
        /// </summary>
        public async UniTask OnLoad(CancellationToken cancellationToken)
        {
            _loadReady = false;
            _newGameLock = true;
            SetGameState(GameStates.Off);
            await UniTask.Yield();
            SetGameState(GameStates.Loading);

            _data.Init();

            var slot = SaveController.GetData(SaveKey);
            if (!slot.TryGetValue("data", out var data))
            {
                // Данных игры в сейве нет (ошибку в лог написал GetData) — играть не во что
                ExitGame();
                return;
            }

            ProcessData.Progress = 0;
            ProcessData.Size = 1;
            Deserialize(data);
            ProcessData.Progress++;
            await UniTask.Yield();

            await WaitForSessionServices(cancellationToken);

            _loadReady = true;
        }

        /// <summary>
        /// Сейв загружен целиком: игра начинается. Загрузка не удалась — выход из игры (<see cref="ExitGame"/>): данные
        /// прежней сессии могли быть частично заменены. Во время загрузки из игры вышли — ничего не делает
        /// </summary>
        private static void CompleteLoad(string guid, bool isSuccess)
        {
            if (!isSuccess)
            {
                ExitGame();
                return;
            }

            if (!_loadReady)
                return;
            _loadReady = false;

            SetGameState(GameStates.Play);
            OnLoadGame?.Invoke();
        }
    }
}