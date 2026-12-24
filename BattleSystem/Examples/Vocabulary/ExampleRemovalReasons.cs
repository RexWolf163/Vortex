namespace Vortex.BattleSystem.Examples.Vocabulary
{
    /// <summary>
    /// Причины снятия черты — ключи, которые снимающий передаёт данными корня снятия, а журнал боя и показ читают, чтобы
    /// по-разному показать конец баффа. Каталога у причин нет. Снятие без ключа (<c>null</c>) допустимо: причина не
    /// названа. Сравнение — порядковое (Ordinal). Значения — не менять.
    /// </summary>
    public static class ExampleRemovalReasons
    {
        /// <summary>Истёк: кончился срок баффа — ходы или полученные удары</summary>
        public const string Expired = "example.removal.expired";

        /// <summary>Заменён: на пешку лёг новый бафф того же пресета, не слабее</summary>
        public const string Replaced = "example.removal.replaced";

        /// <summary>Смерть владельца: погибла пешка, на которой был бафф</summary>
        public const string OwnerDeath = "example.removal.owner-death";
    }
}
