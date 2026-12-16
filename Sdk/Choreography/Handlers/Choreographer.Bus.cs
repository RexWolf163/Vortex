using System;
using System.Collections.Generic;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Шина событий хореографа: выпуск события по ключу из белого списка, синхронная рассылка подписчикам.
    /// </summary>
    /// <remarks>
    /// Ключ вне белого списка — ошибка в лог, рассылки нет. Вложенный выпуск того же ключа (из рассылки этого ключа) —
    /// ошибка в лог и пропуск (защита от цикла); вложенный выпуск другого ключа — сразу.
    /// </remarks>
    public partial class Choreographer
    {
        /// <summary>Ключи, рассылка которых идёт сейчас (вложенные рассылки).</summary>
        private readonly HashSet<string> _raisingKeys = new(StringComparer.Ordinal);

        /// <inheritdoc />
        public void RaiseEvent(string key)
        {
            if (string.IsNullOrEmpty(key) || Array.IndexOf(eventKeys, key) < 0)
            {
                Log.Print(LogLevel.Error, $"[Choreography] «{name}»: ключ события «{key}» вне белого списка.", this);
                return;
            }

            if (!_raisingKeys.Add(key))
            {
                Log.Print(LogLevel.Error,
                    $"[Choreography] «{name}»: вложенный выпуск ключа «{key}» во время его рассылки — пропущен.", this);
                return;
            }

            try
            {
                OnEvent?.Invoke(key);
            }
            finally
            {
                _raisingKeys.Remove(key);
            }
        }
    }
}
