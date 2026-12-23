namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>Причины отказа, которые называет сам пакет. Черта-запрет называет свой ключ</summary>
    public static class AbilityRefusalReasons
    {
        /// <summary>Пешка-владелец мертва</summary>
        public const string Dead = "ability.dead";

        /// <summary>Пешка-владелец заблокирована</summary>
        public const string Blocked = "ability.blocked";

        /// <summary>Виду, который выбирает игрок, не подходит ни одна пешка</summary>
        public const string NoTarget = "ability.no-target";

        /// <summary>Не хватает ресурса; какого — видно по строкам цены</summary>
        public const string NotEnough = "ability.not-enough";
    }
}
