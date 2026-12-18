namespace Vortex.BattleSystem.CoreV2.Model.Enums
{
    /// <summary>
    /// Тип коррекции накопителя — смысл её величины. Порядок аддитивного и мультипликативного сведения задаётся
    /// настройкой ядра (<see cref="ModifierPass"/>); отмена не настраивается и всегда побеждает. Соответствие:
    /// <see cref="Additive"/> ↔ <see cref="ModifierPass.Additive"/> ↔ <see cref="CallKind.RecalcAdditive"/>,
    /// <see cref="Multiplicative"/> ↔ <see cref="ModifierPass.Multiplicative"/> ↔ <see cref="CallKind.RecalcMultiplicative"/>
    /// (переводить явным выбором, не приведением чисел).
    /// </summary>
    public enum CorrectionType
    {
        /// <summary>Аддитивная: величина ×100 прибавляется к сумме метки</summary>
        Additive = 0,

        /// <summary>Мультипликативная: величина — процент ×100, сумма метки умножается на «1 + процент × коэффициент»</summary>
        Multiplicative = 1,

        /// <summary>Отмена: нечистая часть метки обнуляется при любых других коррекциях; величины нет</summary>
        Cancel = 2
    }
}
