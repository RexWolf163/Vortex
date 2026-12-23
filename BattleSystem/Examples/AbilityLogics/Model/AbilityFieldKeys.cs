namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Ключи полей черты-способности; значения полей — ×100. Ключи хранятся в пресетах и сохранениях — не менять.
    /// </summary>
    public static class AbilityFieldKeys
    {
        /// <summary>
        /// Остаток зарядов. Он же — ключ ресурса цены: этим ключом черты других пешек влияют на трату зарядов
        /// </summary>
        public const string Charge = "ability.charge";

        /// <summary>Накопленная скидка маны на следующее применение; ресурсом цены не бывает</summary>
        public const string Discount = "ability.discount";
    }
}
