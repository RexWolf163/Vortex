using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Core.AppSystem.Bus;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.SettingsSystem.Bus;
using Vortex.Core.System.Abstractions;
using Vortex.Core.System.Enums;
using Vortex.Unity.AppSystem.System.TimeSystem;

namespace Vortex.Sdk.Core.GameCore
{
    /// <summary>
    /// Центральная шина-контроллер игры.
    /// Расширяется в пакетах
    /// </summary>
    public partial class GameController : Singleton<GameController>, IReactiveData
    {
        public static event Action OnNewGame;
        public static event Action OnGameStateChanged;
        public event Action OnUpdateData;

        public static event Action OnUpdate
        {
            add => Instance.OnUpdateData += value;
            remove => Instance.OnUpdateData -= value;
        }


#if UNITY_EDITOR
        public static event Action OnEditorGetData;

        private static bool editorGet;
#endif

        private static bool _newGameLock;

        #region Data

        /// <summary>
        /// Модель данных игры
        /// </summary>
        private static GameModel _data;

        public static GameStates GetState() => GetData().State;

        public static T Get<T>() where T : class, GameModel.IGameData => GetData().Get<T>();

        #endregion

        #region GameControl

        /// <summary>
        /// Запуск новой игры. Синхронная обёртка над <see cref="NewGameAsync"/>.
        /// Между вызовом и фактическим переходом в Play может пройти несколько кадров,
        /// если зарегистрированы IGameSessionService, ожидающие готовности.
        /// </summary>
        public static void NewGame() => NewGameAsync().Forget();

        /// <summary>
        /// Запуск новой игры с ожиданием готовности всех IGameSessionService.
        /// </summary>
        public static async UniTask NewGameAsync(CancellationToken cancellationToken = default)
        {
            if (_newGameLock)
                return;
            _newGameLock = true;
            SetGameState(GameStates.Off);
            if (_data == null) GetData();
            _data.Init();
            SetGameState(GameStates.Loading);

            await WaitForSessionServices(cancellationToken);

            SetGameState(GameStates.Play);
            OnNewGame?.Invoke();
        }

        public static void ExitGame()
        {
            _loadReady = false;
            SetGameState(GameStates.Off);
            _newGameLock = false;
        }

        /// <summary>
        /// Завершить текущую игру победой (<see cref="GameStates.Win"/>). Допустимо только из активной
        /// сессии (<see cref="GameStates.Play"/>/<see cref="GameStates.Paused"/>) — иначе игнорируется.
        /// Поднимает <see cref="OnGameStateChanged"/> (квесты/UI/каты/сейв реагируют штатно). Сессию НЕ
        /// закрывает: данные остаются (в т.ч. для статистики), выход — отдельным <see cref="ExitGame"/>.
        /// </summary>
        public static void WinGame() => FinishGame(GameStates.Win);

        /// <summary>
        /// Завершить текущую игру поражением (<see cref="GameStates.Fail"/>). Условия те же, что и у
        /// <see cref="WinGame"/> (только из активной сессии; сессию не закрывает).
        /// </summary>
        public static void FailGame() => FinishGame(GameStates.Fail);

        // Выигрывать/проигрывать можно только идущую сессию — из Off/Loading переход в исход бессмыслен.
        private static void FinishGame(GameStates outcome)
        {
            if (_data == null) GetData();
            if (_data.State != GameStates.Play && _data.State != GameStates.Paused)
                return;
            SetGameState(outcome);
        }

        public static void Exit() => App.Exit();

        /// <summary>
        /// Поставить игру на паузу
        /// </summary>
        /// <param name="pause"></param>
        public static void SetPause(bool pause)
        {
            if (_data == null) GetData();
            switch (pause)
            {
                case true when _data.State == GameStates.Play:
                    SetGameState(GameStates.Paused);
                    break;
                case false when _data.State == GameStates.Paused:
                    SetGameState(GameStates.Play);
                    break;
            }
        }

        #endregion

        #region Subscribe

        /// <summary>
        /// Подписка на обновление данных
        /// </summary>
        /// <param name="action"></param>
        [Obsolete]
        public static void Subscribe(Action action)
        {
            Instance.OnUpdateData -= action;
            Instance.OnUpdateData += action;
        }

        /// <summary>
        /// Отписка от обновления данных
        /// </summary>
        /// <param name="action"></param>
        [Obsolete]
        public static void Unsubscribe(Action action)
        {
            Instance.OnUpdateData -= action;
        }

        /// <summary>
        /// Вызов централизованного события "данные обновились"
        /// </summary>
        public static void CallUpdateEvent() =>
            TimeController.Accumulate(() => Instance.OnUpdateData?.Invoke(), Instance);

        #endregion

        #region Serialization

        public static string Serialize()
        {
            if (_data == null) GetData();
            return _data.Serialize();
        }

        public static void Deserialize(string json)
        {
            _data ??= new GameModel();
            _data.Deserialize(json);
            Instance.OnUpdateData?.Invoke();
        }

        #endregion

        #region Private

        /// <summary>
        /// Модель данных игры
        /// </summary>
        /// <returns></returns>
        private static GameModel GetData()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying && !editorGet)
            {
                editorGet = true;
                _data = new GameModel();
                _data.Init();
                OnEditorGetData?.Invoke();
                editorGet = false;
            }
#endif
            if (_data == null)
            {
                _data = new GameModel();
                _data.Init();
                Instance.OnUpdateData?.Invoke();
            }

            return _data;
        }

        /// <summary>
        /// Обработка глобальных состояний приложения
        /// </summary>
        /// <param name="state"></param>
        private static void OnApplicationStateChanged(AppStates state)
        {
            switch (state)
            {
                case AppStates.Unfocused:
                    if (Settings.Data().PauseOnUnfocus)
                        SetPause(true);
                    break;
                case AppStates.Running:
                    break;
                case AppStates.Loading:
                    break;
                case AppStates.Saving:
                    break;
                case AppStates.Stopping:
                    Dispose();
                    break;
            }
        }

        private static void SetGameState(GameStates state)
        {
            if (_data == null) GetData();
            if (state == _data.State)
                return;
            _data.State = state;
            OnGameStateChanged?.Invoke();
        }

        protected override void OnInstantiate()
        {
            App.OnStateChanged += OnApplicationStateChanged;
        }

        protected override void OnDispose()
        {
            App.OnStateChanged -= OnApplicationStateChanged;
        }

        #endregion
    }
}