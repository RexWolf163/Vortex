namespace Vortex.BattleSystem.ImpactRules.Model.Enums
{
    /// <summary>
    /// Способ, которым величина модификатора входит в игровое значение. Порядок сведения задаёт пересчёт, а не
    /// числовые значения перечисления. Имена и значения не менять, новые — только в конец.
    /// </summary>
    public enum ModifierType
    {
        /// <summary>Прибавка: величина ×100</summary>
        Additive = 0,

        /// <summary>Множитель «1 + процент»: величина — процент ×100 (20 % = 2000)</summary>
        Multiplicative = 1
    }
}
