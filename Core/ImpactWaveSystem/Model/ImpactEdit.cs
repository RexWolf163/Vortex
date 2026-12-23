namespace Vortex.Core.ImpactWaveSystem.Model
{
    /// <summary>
    /// Одна запись в накопитель управляемого поля в пределах кадра: кто записал и как изменился накопитель.
    /// Вид записи («установить» или «добавить») не хранится — он виден по разнице значений до и после.
    /// </summary>
    public readonly struct ImpactEdit
    {
        /// <summary>
        /// Подпись автора записи — непрозрачный ключ потребителя; оркестратор сравнивает подписи только
        /// на равенство (<see cref="object.Equals(object, object)"/>). Ключ должен быть неизменяемым,
        /// с согласованными Equals и GetHashCode; ключ значимого типа упаковывается при каждой записи.
        /// </summary>
        public object Signature { get; }

        /// <summary>Значение накопителя до записи.</summary>
        public long AccumulatorBefore { get; }

        /// <summary>Значение накопителя после записи.</summary>
        public long AccumulatorAfter { get; }

        internal ImpactEdit(object signature, long accumulatorBefore, long accumulatorAfter)
        {
            Signature = signature;
            AccumulatorBefore = accumulatorBefore;
            AccumulatorAfter = accumulatorAfter;
        }
    }
}
