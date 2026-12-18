namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Итог кадра по цели, полю и метке: сырая сумма вкладов и итог после коррекций, округлённый до 0,01 для показа.
    /// Коррекции поштучно хранит накопитель. Не сохраняется.
    /// </summary>
    /// <remarks>
    /// Изменение поля считается из точных итогов всех меток одним округлением (И-П5), а не из показанных итогов: сумма
    /// показанных итогов меток может разойтись с изменением поля на ±0,01.
    /// </remarks>
    public readonly struct FrameOutcome
    {
        /// <summary>
        /// Итог по метке
        /// </summary>
        /// <param name="target">Цель — модель, которой принадлежит поле</param>
        /// <param name="field">Поле</param>
        /// <param name="tag">Метка вида воздействия</param>
        /// <param name="raw">Сырая сумма вкладов ×100</param>
        /// <param name="result">Итог после коррекций ×100, округлён до 0,01 для показа</param>
        /// <param name="cancelled">Метка отменена</param>
        internal FrameOutcome(object target, ParameterField field, string tag, long raw, long result, bool cancelled)
        {
            Target = target;
            Field = field;
            Tag = tag;
            Raw = raw;
            Result = result;
            Cancelled = cancelled;
        }

        /// <summary>Цель — модель, которой принадлежит поле</summary>
        public object Target { get; }

        /// <summary>Поле</summary>
        public ParameterField Field { get; }

        /// <summary>Метка вида воздействия</summary>
        public string Tag { get; }

        /// <summary>Сырая сумма вкладов ×100</summary>
        public long Raw { get; }

        /// <summary>
        /// Итог после коррекций ×100, округлён до 0,01 для показа; изменение поля — из точных итогов (расхождение ±0,01)
        /// </summary>
        public long Result { get; }

        /// <summary>Метка отменена</summary>
        public bool Cancelled { get; }
    }
}
