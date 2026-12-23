using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Traits.Controllers
{
    /// <summary>
    /// Признак «пакет ждёт ответа стратегии проверки или плана»: пока он стоит, изменяющие команды отказывают —
    /// стратегии только читают. Здесь же — способности, проверка которых сейчас отвечает: проверка, спросившая сама себя,
    /// отказывает исключением. Единственный писатель; отметки стоят только на время вызова стратегии.
    /// </summary>
    internal static class StrategyCallController
    {
        private static readonly List<TraitInstance> Checking = new();

        /// <summary>Идёт вызов стратегии</summary>
        internal static bool IsAwaiting { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart()
        {
            IsAwaiting = false;
            Checking.Clear();
        }

        /// <summary>
        /// Поставить признак на время вызова стратегии; выход из области возвращает прежний — вложенный запрос проверки
        /// из стратегии его не снимает
        /// </summary>
        internal static CallScope Enter()
        {
            var previous = IsAwaiting;
            IsAwaiting = true;
            return new CallScope(previous, false);
        }

        /// <summary>
        /// То же для стратегии проверки: ещё и отметить, что отвечает проверка этой способности
        /// </summary>
        /// <param name="ability">Способность, проверку которой спрашивают</param>
        /// <exception cref="InvalidOperationException">
        /// Проверка этой способности уже отвечает: она спросила сама себя — прямо или через другие способности
        /// </exception>
        internal static CallScope EnterCheck(TraitInstance ability)
        {
            if (Checking.Contains(ability))
                throw new InvalidOperationException(
                    $"Проверка запуска способности {ability} спросила сама себя — бесконечная рекурсия. Цепочка запросов: " +
                    $"{string.Join(" → ", Checking)} → {ability}.");

            var previous = IsAwaiting;
            IsAwaiting = true;
            Checking.Add(ability);
            return new CallScope(previous, true);
        }

        /// <summary>
        /// Область вызова стратегии: при выходе возвращает прежний признак, а у проверки снимает и последнюю отметку
        /// </summary>
        internal readonly struct CallScope : IDisposable
        {
            private readonly bool _previous;
            private readonly bool _isCheck;

            internal CallScope(bool previous, bool isCheck)
            {
                _previous = previous;
                _isCheck = isCheck;
            }

            public void Dispose()
            {
                IsAwaiting = _previous;
                if (_isCheck)
                    Checking.RemoveAt(Checking.Count - 1);
            }
        }
    }
}
