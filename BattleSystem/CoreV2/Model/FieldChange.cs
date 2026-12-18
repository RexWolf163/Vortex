namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Изменение значения поля в кадре: цель, поле, значение до и после. Причин здесь нет — они в кадре. Не сохраняется.
    /// </summary>
    public readonly struct FieldChange
    {
        /// <summary>
        /// Изменение поля
        /// </summary>
        /// <param name="target">Цель — модель, которой принадлежит поле</param>
        /// <param name="field">Поле</param>
        /// <param name="before">Значение до ×100</param>
        /// <param name="after">Значение после ×100</param>
        /// <param name="isRecalc">Изменение внесено пересчётом производного</param>
        internal FieldChange(object target, ParameterField field, int before, int after, bool isRecalc)
        {
            Target = target;
            Field = field;
            Before = before;
            After = after;
            IsRecalc = isRecalc;
        }

        /// <summary>Цель — модель, которой принадлежит поле</summary>
        public object Target { get; }

        /// <summary>Поле</summary>
        public ParameterField Field { get; }

        /// <summary>Значение до ×100</summary>
        public int Before { get; }

        /// <summary>Значение после ×100</summary>
        public int After { get; }

        /// <summary>Изменение внесено пересчётом производного</summary>
        public bool IsRecalc { get; }
    }
}
