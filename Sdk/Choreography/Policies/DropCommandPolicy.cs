using System;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.Sdk.Choreography.Policies
{
    /// <summary>
    /// Политика «отбросить»: пока прогон идёт (или запуск уже поставлен в волну), команда отбрасывается с
    /// предупреждением в лог. Отброшенная команда сигнала конца не даёт.
    /// </summary>
    [Serializable]
    public sealed class DropCommandPolicy : ChoreographyCommandPolicy
    {
        /// <inheritdoc />
        protected internal override void OnCommand(int chainIndex)
        {
            if (!View.IsRunning)
            {
                Start(chainIndex);
                return;
            }

            Log.Print(LogLevel.Warning,
                $"[Choreography] команда «{View.Scheme.Chains[chainIndex].Command}» отброшена: прогон идёт.", this);
        }

        /// <inheritdoc />
        protected internal override void OnChainEnded(bool interrupted)
        {
        }

        /// <inheritdoc />
        protected internal override string Description =>
            "Отбросить: пока цепочка идёт, новая команда отбрасывается с предупреждением в лог и сигнала конца " +
            "не даёт.";
    }
}
