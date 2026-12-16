using System;

namespace Vortex.Sdk.Choreography.Policies
{
    /// <summary>
    /// Политика «в очередь»: пока прогон идёт (или запуск уже поставлен в волну), команда откладывается и
    /// запускается по завершении цепочки. Отложенная одна — последняя побеждает; прерывание её сбрасывает.
    /// </summary>
    [Serializable]
    public sealed class QueueCommandPolicy : ChoreographyCommandPolicy
    {
        /// <summary>Отложенная цепочка; −1 — нет. Рантайм-состояние, не сериализуется.</summary>
        private int _deferred = -1;

        /// <inheritdoc />
        protected internal override void OnCommand(int chainIndex)
        {
            if (View.IsRunning)
                _deferred = chainIndex;
            else
                Start(chainIndex);
        }

        /// <inheritdoc />
        protected internal override void OnChainEnded(bool interrupted)
        {
            if (interrupted)
            {
                _deferred = -1;
                return;
            }

            if (_deferred < 0)
                return;

            var chainIndex = _deferred;
            _deferred = -1;
            Start(chainIndex);
        }

        /// <inheritdoc />
        protected internal override string Description =>
            "В очередь: пока цепочка идёт, команда откладывается и запускается по её завершении. " +
            "Отложенная команда одна — побеждает последняя; при прерывании цепочки отложенная сбрасывается.";
    }
}
