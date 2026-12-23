using System;
using Cysharp.Threading.Tasks;
using Naninovel;
using UnityEngine;
using UniTask = Cysharp.Threading.Tasks.UniTask;

namespace Vortex.NaniExtensions.Core
{
    /// <summary>
    /// Шлюз запуска сценариев: владелец — билет (<see cref="NaniStartTicket"/>), граница сессии меняет эпоху и
    /// отбирает шлюз, счётчик идущих <c>Load</c> не даёт двум загрузкам идти параллельно. Берут шлюз
    /// <see cref="PlayScript"/>, координатор восстановления и шов.
    /// </summary>
    /// <remarks>
    /// Держатель билета отпускает шлюз на нормальных путях. Координатор и шов на исключении загрузки или проигрывания
    /// шлюз не снимают (fail-fast) — его отбирает ближайшая граница сессии (Off/Win/Fail, новая игра, сброс при
    /// загрузке). <see cref="PlayScript"/> свой шлюз отпускает и на исключении (запуск не блокирует сюжет).
    /// </remarks>
    public static partial class NaniWrapper
    {
        /// <summary>Владелец шлюза; <c>null</c> — свободен. Меняет только <see cref="SetGateOwner"/></summary>
        private static NaniStartTicket _gateOwner;

        /// <summary>Эпоха сессии: меняется на каждой границе сессии</summary>
        private static int _sessionEpoch;

        /// <summary>Идущих загрузок сценария (<c>IScriptLoader.Load</c>) через шлюз</summary>
        private static int _loadsInFlight;

        /// <summary>
        /// Шлюз запуска занят (запуск через <see cref="PlayScript"/> или восстановление). Учитывается в
        /// <see cref="NaniIsPlaying"/>.
        /// </summary>
        public static bool IsStartingScript => _gateOwner != null;

        /// <summary>
        /// Эпоха сессии: меняется на каждой границе сессии (Off/Win/Fail, новая игра, сброс при загрузке). Читатели
        /// сверяют по ней, что запомненное относится к текущей сессии.
        /// </summary>
        public static int SessionEpoch => _sessionEpoch;

        /// <summary>Занять шлюз синхронно: свободен — новый билет становится владельцем; занят — <c>null</c></summary>
        public static NaniStartTicket TryAcquireStartGate()
        {
            if (_gateOwner != null)
                return null;
            SetGateOwner(new NaniStartTicket());
            return _gateOwner;
        }

        // Шлюз входит в условия запрошенного сейва — замок пересчитывается с каждой сменой владельца
        private static void SetGateOwner(NaniStartTicket ticket)
        {
            _gateOwner = ticket;
            RefreshSaveLock();
        }

        /// <summary>Владеет ли билет шлюзом сейчас</summary>
        public static bool HoldsStartGate(NaniStartTicket ticket) =>
            ticket != null && ReferenceEquals(ticket, _gateOwner);

        /// <summary>Отпустить шлюз, если билет — владелец; иначе ничего (после границы сессии — законно)</summary>
        public static void ReleaseStartGate(NaniStartTicket ticket)
        {
            if (HoldsStartGate(ticket))
                SetGateOwner(null);
        }

        /// <summary>
        /// Поставить состояние цепочки под билетом: <c>null</c>-корень — цепочки нет; иначе новое состояние (без
        /// <paramref name="resumable"/> источник и переменные пусты; переменные копируются).
        /// </summary>
        /// <exception cref="InvalidOperationException">Билет не владеет шлюзом</exception>
        /// <exception cref="ArgumentException">Корень пустой или из пробелов (нет цепочки — только <c>null</c>)</exception>
        public static void SetChainState(NaniStartTicket ticket, string root, bool resumable, string sourceQuestGuid,
            int sourceWaitStopOrdinal, System.Collections.Generic.IReadOnlyList<CustomVariable> startVariables)
        {
            if (!HoldsStartGate(ticket))
                throw new InvalidOperationException("[NaniWrapper] SetChainState: билет не владеет шлюзом запуска.");
            if (root == null)
            {
                ResetChain();
                return;
            }

            if (string.IsNullOrWhiteSpace(root))
                throw new ArgumentException("Пустой корень цепочки: «цепочки нет» — только null.", nameof(root));
            ReplaceChain(root, resumable, sourceQuestGuid, sourceWaitStopOrdinal, startVariables);
        }

        /// <summary>
        /// Загрузить сценарий под билетом (с позиции <paramref name="playlistIndex"/> — для прогрева ресурсов).
        /// Сначала ждёт окончания идущих загрузок. <c>false</c> — билет потерян (граница сессии) до или во время
        /// загрузки. Исключение загрузки не глотается и шлюз не снимает.
        /// </summary>
        public static async Cysharp.Threading.Tasks.UniTask<bool> LoadHeld(NaniStartTicket ticket, string path,
            int playlistIndex = 0)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Пустой путь сценария.", nameof(path));
            if (!HoldsStartGate(ticket))
                return false;

            while (_loadsInFlight > 0)
            {
                await UniTask.Yield();
                if (!HoldsStartGate(ticket))
                    return false;
            }

            _loadsInFlight++;
            try
            {
                await Engine.GetServiceOrErr<IScriptLoader>().Load(path, playlistIndex);
            }
            finally
            {
                _loadsInFlight--;
            }

            return HoldsStartGate(ticket);
        }

        /// <summary>
        /// Начать проигрывание под билетом и отпустить шлюз; <paramref name="restored"/> — поднять
        /// <see cref="OnSceneRestored"/>. Исключение проигрывания уходит выше, шлюз остаётся занятым.
        /// </summary>
        /// <exception cref="InvalidOperationException">Билет не владеет шлюзом</exception>
        public static void PlayHeld(NaniStartTicket ticket, string path, int playlistIndex, bool restored)
        {
            if (!HoldsStartGate(ticket))
                throw new InvalidOperationException("[NaniWrapper] PlayHeld: билет не владеет шлюзом запуска.");

            ScriptPlayer.Play(path, playlistIndex);
            // Подписчики OnPlay внутри Play могли поднять границу сессии и новый захват — чужой шлюз не трогаем
            if (!HoldsStartGate(ticket))
                return;
            SetGateOwner(null);
            if (restored)
                RaiseSceneRestored();
        }

        // Граница сессии: новая эпоха, шлюз отобран (в том числе после fail-fast)
        private static void EndSession()
        {
            _sessionEpoch++;
            SetGateOwner(null);
        }

        private static void RaiseSceneRestored()
        {
            var handlers = OnSceneRestored;
            if (handlers == null)
                return;
            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action)handler).Invoke();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }
    }
}
