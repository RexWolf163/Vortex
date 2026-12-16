using Vortex.Sdk.Choreography.Model;

namespace Vortex.Sdk.Choreography.Abstractions
{
    /// <summary>
    /// Проекция прогона хореографа на чтение: идёт ли цепочка, индекс цепочки и шаг, схема.
    /// Объекта прогона и замка готовности не отдаёт.
    /// </summary>
    public interface IChoreographyStateView
    {
        /// <summary>
        /// Идёт ли цепочка или её запуск уже поставлен в волну «команда».
        /// </summary>
        bool IsRunning { get; }

        /// <summary>
        /// Индекс идущей цепочки в <see cref="ChoreographyScheme.Chains"/>; −1 вне прогона.
        /// </summary>
        int ChainIndex { get; }

        /// <summary>
        /// Индекс текущего шага в точках идущей цепочки; −1 вне прогона.
        /// </summary>
        int Step { get; }

        /// <summary>
        /// Схема, по которой читаются индексы цепочки и шага.
        /// </summary>
        ChoreographyScheme Scheme { get; }
    }
}
