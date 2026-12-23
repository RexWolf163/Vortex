using System.Collections.Generic;

namespace Vortex.Core.ImpactWaveSystem.Model
{
    /// <summary>
    /// Изменение одного поля за кадр: ссылка на поле, значение до и после закрытия кадра, записи в накопитель.
    /// Текущее значение поля по ссылке может отличаться от <see cref="ValueAfter"/> — поле меняют следующие кадры.
    /// У корня превью «до» и «после» — слот превью, а поле по ссылке вне области превью отдаёт настоящее значение.
    /// </summary>
    public readonly struct ImpactFieldChange
    {
        /// <summary>Поле.</summary>
        public ImpactField Field { get; }

        /// <summary>Значение поля до закрытия кадра.</summary>
        public long ValueBefore { get; }

        /// <summary>Записи в накопитель за кадр — копия.</summary>
        public IReadOnlyList<ImpactEdit> Edits { get; }

        /// <summary>Значение поля после закрытия кадра.</summary>
        public long ValueAfter { get; }

        internal ImpactFieldChange(ImpactField field, long valueBefore, ImpactEdit[] edits, long valueAfter)
        {
            Field = field;
            ValueBefore = valueBefore;
            Edits = edits;
            ValueAfter = valueAfter;
        }
    }
}
