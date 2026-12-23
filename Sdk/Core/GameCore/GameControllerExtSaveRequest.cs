using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.SaveSystem.Bus;

namespace Vortex.Sdk.Core.GameCore
{
    /// <summary>
    /// Запрошенный сейв: любой код просит сохранить игру (<see cref="RequestSave"/>), а сохраняется она при первой
    /// возможности — когда открыт <see cref="SaveLock"/>.
    /// </summary>
    public partial class GameController
    {
        /// <summary>
        /// Замок запрошенного сейва: пока его держит хоть кто-то, запрос ждёт; открылся — сейв идёт в конце кадра.
        /// На время записи любого сейва замок держит сам контроллер. Прямых сохранений (<c>SaveController.Save</c>,
        /// ручной сейв) замок не касается.
        /// </summary>
        public static MultiLock SaveLock { get; } = new();

        /// <summary>
        /// Пора записать запрошенный сейв. Поднимается в конце кадра — превью снимается сразу. Куда и под каким
        /// именем писать, решает подписчик
        /// </summary>
        public static event Action OnRequestedSave;

        /// <summary>Держатель замка на время записи сейва</summary>
        private static readonly object SaveWriting = new();

        /// <summary>Сейв запрошен и ещё не начат</summary>
        private static bool _saveRequested;

        /// <summary>Конец кадра уже ожидается: повторный запрос второго ожидания не заводит</summary>
        private static bool _saveScheduled;

        [RuntimeInitializeOnLoadMethod]
        private static void InitSaveRequest()
        {
            _saveRequested = false;
            _saveScheduled = false;
            SaveLock.Unlock(SaveWriting);

            SaveLock.IsLocked.OnUpdateData -= TryStartRequestedSave;
            SaveLock.IsLocked.OnUpdateData += TryStartRequestedSave;
            OnGameStateChanged -= DropSaveRequestOutOfSession;
            OnGameStateChanged += DropSaveRequestOutOfSession;
            SaveController.OnLoadStart -= DropSaveRequest;
            SaveController.OnLoadStart += DropSaveRequest;
            SaveController.OnSaveStart -= HoldSaveLock;
            SaveController.OnSaveStart += HoldSaveLock;
            SaveController.OnSaveComplete -= ReleaseSaveLock;
            SaveController.OnSaveComplete += ReleaseSaveLock;
        }

        /// <summary>
        /// Попросить сохранить игру. Запросы, пришедшие до начала записи, дают один сейв; запрос во время записи —
        /// новый сейв после неё. Один запрос — одна попытка: при сбое записи повтора нет. Удачную запись сообщает
        /// <see cref="SaveController.OnSaved"/>. Выход из игры, новая игра и загрузка запрос снимают.
        /// Вне идущей игры (<see cref="GameStates.Play"/>, <see cref="GameStates.Paused"/>) — ошибка в лог.
        /// </summary>
        public static void RequestSave()
        {
            if (!IsInSession())
            {
                Debug.LogError($"[GameController] RequestSave: игра не идёт ({GetState()}) — запрос отклонён.");
                return;
            }

            _saveRequested = true;
            TryStartRequestedSave();
        }

        private static bool IsInSession() => GetState() is GameStates.Play or GameStates.Paused;

        private static void DropSaveRequestOutOfSession()
        {
            if (!IsInSession())
                DropSaveRequest();
        }

        private static void DropSaveRequest() => _saveRequested = false;

        private static void HoldSaveLock() => SaveLock.Lock(SaveWriting);

        private static void ReleaseSaveLock() => SaveLock.Unlock(SaveWriting);

        private static void TryStartRequestedSave()
        {
            if (_saveRequested && !_saveScheduled && !SaveLock.IsLocked.Value)
                StartRequestedSave().Forget(Debug.LogException);
        }

        private static async UniTask StartRequestedSave()
        {
            _saveScheduled = true;
            await UniTask.WaitForEndOfFrame();
            _saveScheduled = false;

            // За кадр замок могли закрыть (запрос дождётся открытия), а сессию — закончить (запрос снят)
            if (!_saveRequested || SaveLock.IsLocked.Value)
                return;

            _saveRequested = false;
            if (OnRequestedSave == null)
            {
                Debug.LogError("[GameController] Запрошенный сейв некому записать: на OnRequestedSave нет подписчика.");
                return;
            }

            OnRequestedSave.Invoke();
        }
    }
}
