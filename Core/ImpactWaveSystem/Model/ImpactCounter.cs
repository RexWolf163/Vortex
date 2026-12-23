using Vortex.Core.ImpactWaveSystem.Model.Runtime;

namespace Vortex.Core.ImpactWaveSystem.Model
{
    /// <summary>
    /// Волновой счётчик: обычное целое число потребителя, которое меняют капсулы и реакции, со слотом превью. Запись
    /// видна сразу; в области превью число читается из слота и пишется в слот.
    /// </summary>
    /// <remarks>
    /// <list type="number">
    /// <item>Для чисел, которым не нужен накопитель: сколько раз что-то случилось. Значение, которое складывают несколько
    /// участников кадра, — <see cref="ImpactField"/>.</item>
    /// <item>Пишет владелец счётчика операцией <c>SetValue</c> в любой момент; подписи, записи в лог кадра и замка
    /// нет. При сбое корня записанное не откатывается.</item>
    /// <item>Оркестратор счётчиков не видит: слот перед превью сбрасывает потребитель.</item>
    /// </list>
    /// </remarks>
    public sealed class ImpactCounter
    {
        /// <summary>Текущее число; в области превью — слот превью.</summary>
        public int Value => ImpactWaveState.IsPreviewRead ? Preview : StoredValue;

        /// <summary>Настоящее число — независимо от области.</summary>
        internal int StoredValue { get; set; }

        /// <summary>Слот превью.</summary>
        internal int Preview { get; set; }
    }
}
