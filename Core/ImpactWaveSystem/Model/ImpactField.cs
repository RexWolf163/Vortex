using System.Collections.Generic;
using Vortex.Core.ImpactWaveSystem.Model.Runtime;

namespace Vortex.Core.ImpactWaveSystem.Model
{
    /// <summary>
    /// Управляемое числовое значение участника с отложенной записью: значение, накопитель текущего кадра и лог записей
    /// в накопитель за кадр.
    /// </summary>
    /// <remarks>
    /// <list type="number">
    /// <item>Поле создаёт потребитель в составе своей модели сразу с начальным значением.</item>
    /// <item>После создания значение меняет только оркестратор — закрытием кадра. Операции прямой записи значения нет ни
    /// у кого, в том числе у держателя модели.</item>
    /// <item>Пока поднят признак превью, настоящее значение не меняется: итог кадра пишется в слот превью. Слот занимает
    /// первое изменение, начиная с настоящего значения; снимает его опускание признака. Готовить поле к превью не
    /// нужно.</item>
    /// <item>Два канала чтения: <see cref="Value"/> — что видит система сейчас, <see cref="RealValue"/> — настоящее
    /// значение. Капсулы и реакции читают только <see cref="Value"/>.</item>
    /// <item>Поле узнаётся по ссылке на объект: запись кадра хранит ссылку на поле, поэтому поле не копируют и не пересоздают в модели.</item>
    /// <item>Поля другого типа в модели потребителя оркестратором не управляются: их изменение капсулами — вне ответственности оркестратора.</item>
    /// </list>
    /// </remarks>
    public sealed class ImpactField
    {
        /// <summary>Поле с начальным значением.</summary>
        /// <param name="value">Начальное значение.</param>
        public ImpactField(long value = 0) => RealValue = value;

        /// <summary>
        /// Значение, каким его видит система сейчас: признак превью поднят и превью меняло поле — итог превью, иначе
        /// настоящее значение.
        /// </summary>
        public long Value => IsPreviewTaken && ImpactWaveState.IsPreview ? Preview : RealValue;

        /// <summary>
        /// Настоящее значение независимо от признака превью. Пока признак опущен, совпадает с <see cref="Value"/>.
        /// </summary>
        public long RealValue { get; internal set; }

        /// <summary>Слот превью: итог закрытых кадров превью. Имеет смысл, только пока <see cref="IsPreviewTaken"/>.</summary>
        internal long Preview { get; set; }

        /// <summary>Слот превью занят: превью меняло поле, поле — в списке занятых слотов.</summary>
        internal bool IsPreviewTaken { get; set; }

        /// <summary>Накопитель изменений текущего кадра.</summary>
        public long Accumulator { get; internal set; }

        /// <summary>Записи в накопитель за текущий кадр.</summary>
        internal List<ImpactEdit> Edits { get; } = new List<ImpactEdit>();
    }
}
