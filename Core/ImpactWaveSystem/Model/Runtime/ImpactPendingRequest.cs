using Vortex.Core.ImpactWaveSystem.Abstractions;

namespace Vortex.Core.ImpactWaveSystem.Model.Runtime
{
    /// <summary>
    /// Запрос на новый кадр, принятый сборщиком: запрос (цели уже скопированы), капсула источника и подпись
    /// автора-реакции. Глубина и цепочка нового кадра выводятся из кадра, в котором запрос собран.
    /// </summary>
    internal readonly struct ImpactPendingRequest
    {
        /// <summary>Запрос.</summary>
        internal ImpactRequest Request { get; }

        /// <summary>Капсула источника на момент приёма запроса.</summary>
        internal IImpactCapsule Capsule { get; }

        /// <summary>Подпись реакции, добавившей запрос.</summary>
        internal object Author { get; }

        internal ImpactPendingRequest(ImpactRequest request, IImpactCapsule capsule, object author)
        {
            Request = request;
            Capsule = capsule;
            Author = author;
        }
    }
}
