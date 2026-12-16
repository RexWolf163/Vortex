using UnityEngine;

namespace Vortex.Sdk.Choreography.Abstractions
{
    /// <summary>
    /// Цель движения: её текущая мировая позиция, которая может меняться между чтениями.
    /// </summary>
    public interface IMoveTarget
    {
        /// <summary>
        /// Текущая мировая позиция цели.
        /// </summary>
        Vector3 WorldPosition { get; }
    }
}
