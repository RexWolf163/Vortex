using System;
using System.Linq;
using UnityEngine;

namespace Vortex.Sdk.Quests
{
    /// <summary>
    /// Порядок прохода и событие подготовки при загрузке.
    /// Проходы контроллера (цикл загрузки, каждый уровень проверки старта, оба прохода прерываний) перебирают квесты
    /// в порядке <see cref="GetPassOrder"/>, вычисленном в начале прохода; фильтр по состоянию проверяется на месте.
    /// </summary>
    public static partial class QuestController
    {
        /// <summary>
        /// Порядок прохода: прогретые раньше, затем по приоритету по убыванию; при равенстве — порядок индекса
        /// (сортировка устойчивая). Каждый вызов — новый снимок на момент вызова: изменение прогрева во время прохода
        /// действует со следующего прохода.
        /// Читает индекс контроллера без проверки: вызывать, когда индекс есть (проходы контроллера, монитор в Play).
        /// </summary>
        internal static QuestModel[] GetPassOrder() =>
            _data.Index.Values
                .OrderByDescending(q => q.IsWarm)
                .ThenByDescending(q => q.Priority)
                .ToArray();

        /// <summary>
        /// Вызов <see cref="OnLoadPreparation"/>: пока он идёт, поднят признак подготовки (точка старта допустима,
        /// <see cref="Run(QuestModel)"/> отклоняется); после — прежнее значение признака.
        /// Каждый подписчик вызывается изолированно: исключение пишется в лог, остальные подписчики и загрузка
        /// продолжаются.
        /// Подписчику нельзя запускать загрузку, выход или новую игру: смена состояния игры синхронно сбросит
        /// квесты посреди события.
        /// </summary>
        private static void RaiseLoadPreparation()
        {
            var handlers = OnLoadPreparation;
            if (handlers == null)
                return;

            var outer = _inLoadPreparation;
            _inLoadPreparation = true;
            try
            {
                foreach (var handler in handlers.GetInvocationList())
                {
                    try
                    {
                        ((Action)handler).Invoke();
                    }
                    catch (Exception exception)
                    {
                        Debug.LogError("[QuestController] Исключение подписчика OnLoadPreparation " +
                                       $"{handler.Method.DeclaringType?.Name}.{handler.Method.Name}: {exception}");
                    }
                }
            }
            finally
            {
                _inLoadPreparation = outer;
            }
        }

        /// <summary>
        /// Сброс признака подготовки при старте сессии: при выключенной перезагрузке домена статика переживает
        /// выход из Play.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLoadPreparation() => _inLoadPreparation = false;
    }
}
