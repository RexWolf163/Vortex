namespace Vortex.BattleSystem.Traits.Model
{
    /// <summary>
    /// Ключи причин отказа запуска, которые даёт сам пакет; причины отказа стратегии проверки запуска — её ключи.
    /// Значения — контракт потребителей (UI, ИИ, логи): не менять.
    /// </summary>
    public static class LaunchRejectReasons
    {
        /// <summary>Не действует: способности нет в наборе своей пешки со статусом «действует»</summary>
        public const string Inactive = "traits.inactive";

        /// <summary>Недопустимые цели: выбранные цели — не подмножество допустимых из ответа проверки запуска</summary>
        public const string InvalidTargets = "traits.invalid-targets";

        /// <summary>
        /// Нарушение контракта проверки запуска: стратегия вернула незаданный ответ, «нет» с пустым ключом или допустимые
        /// цели вне кандидатов. Ошибка вёрстки стратегии, а не
        /// доменный отказ — показывать игроку как причину не нужно
        /// </summary>
        public const string CheckContractViolation = "traits.check-contract-violation";
    }
}
