using Vortex.Core.ImpactWaveSystem.Model.Runtime;

namespace Vortex.Core.ImpactWaveSystem.Model
{
    /// <summary>
    /// Волновой счётчик: обычное целое число потребителя, которое меняют капсулы и реакции, со слотом превью. Запись
    /// видна сразу; пока поднят признак превью, она ложится в слот, а настоящее число не меняется.
    /// </summary>
    /// <remarks>
    /// <list type="number">
    /// <item>Для чисел, которым не нужен накопитель: сколько раз что-то случилось. Значение, которое складывают несколько
    /// участников кадра, — <see cref="ImpactField"/>.</item>
    /// <item>Пишет владелец счётчика операцией <c>SetValue</c> в любой момент; подписи, записи в лог кадра и замка
    /// нет. При сбое корня записанное не откатывается.</item>
    /// <item>Слот занимает первая запись под признаком — в том числе вне волны, снимает опускание признака. Готовить
    /// счётчик к превью не нужно.</item>
    /// <item>Капсулы и реакции читают только <see cref="Value"/>.</item>
    /// </list>
    /// </remarks>
    public sealed class ImpactCounter
    {
        /// <summary>
        /// Число, каким его видит система сейчас: признак превью поднят и превью меняло счётчик — итог превью, иначе
        /// настоящее число.
        /// </summary>
        public int Value => IsPreviewTaken && ImpactWaveState.IsPreview ? Preview : RealValue;

        /// <summary>
        /// Настоящее число независимо от признака превью. Пока признак опущен, совпадает с <see cref="Value"/>.
        /// </summary>
        public int RealValue { get; internal set; }

        /// <summary>Слот превью. Имеет смысл, только пока <see cref="IsPreviewTaken"/>.</summary>
        internal int Preview { get; set; }

        /// <summary>Слот превью занят: превью меняло счётчик, счётчик — в списке занятых слотов.</summary>
        internal bool IsPreviewTaken { get; set; }
    }
}
