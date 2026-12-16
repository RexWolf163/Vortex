using System;

namespace Vortex.Sdk.Choreography.Policies
{
    /// <summary>
    /// Политика «прервать» (по умолчанию): каждая команда запускается; идущая цепочка в волне запуска закрывается
    /// как прерванная. Две команды до волны — запускается последняя, у вытесненной сигнала нет.
    /// </summary>
    [Serializable]
    public sealed class InterruptCommandPolicy : ChoreographyCommandPolicy
    {
        /// <inheritdoc />
        protected internal override void OnCommand(int chainIndex) => Start(chainIndex);

        /// <inheritdoc />
        protected internal override void OnChainEnded(bool interrupted)
        {
        }

        /// <inheritdoc />
        protected internal override string Description =>
            "Прервать: команда запускается в ближайшей волне; идущая цепочка закрывается как прерванная. " +
            "Из нескольких команд до волны запускается последняя.";
    }
}
