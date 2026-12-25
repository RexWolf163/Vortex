using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Bus;

namespace Vortex.BattleSystem.Examples.BattleUi
{
    /// <summary>
    /// Перевод боя в «Отказ» из интерфейса: исключение асинхронного шага иначе осталось бы только в логе, а бой молча
    /// стоял бы дальше
    /// </summary>
    internal static class BattleUiTools
    {
        /// <summary>
        /// Увести бой в «Отказ». Бой перевод не принял (выключен, уже отказал, идёт его рассылка или шаг) — исключение в лог
        /// </summary>
        /// <param name="text">Что делал интерфейс</param>
        /// <param name="exception">Исключение</param>
        internal static void Fault(string text, Exception exception)
        {
            if (!BattleBus.Fault($"Интерфейс боя: {text}.", exception))
                Debug.LogException(exception);
        }

        /// <summary>
        /// То же на следующем кадре — для работы, которую начинает рассылка боя: исключение до первого ожидания возникает
        /// ещё внутри неё, а оттуда бой перевод не принимает. За этот кадр работу отменили — исключение в лог
        /// </summary>
        /// <param name="text">Что делал интерфейс</param>
        /// <param name="exception">Исключение</param>
        /// <param name="token">Отмена работы</param>
        internal static async UniTask FaultNextFrame(string text, Exception exception, CancellationToken token)
        {
            if (await UniTask.NextFrame(token).SuppressCancellationThrow())
                Debug.LogException(exception);
            else
                Fault(text, exception);
        }
    }
}
