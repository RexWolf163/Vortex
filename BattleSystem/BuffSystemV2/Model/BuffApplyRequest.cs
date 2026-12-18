namespace Vortex.BattleSystem.BuffSystemV2.Model
{
    /// <summary>
    /// Заявка наложения баффа: сила ×100 и признак «врождённый» — непрозрачный носитель (<c>Bearer</c>) ссылки на
    /// капсулу описания при применении на новом экземпляре (отклонение О-89). Ядро заявку не толкует, логики её не видят
    /// (во вход логики подставляется носитель экземпляра, О-90); тело капсулы описания читает её один раз при входе.
    /// Неизменяема. Id пресета и целей здесь нет — их знают описание и вход капсулы. Не сохраняется.
    /// </summary>
    internal sealed class BuffApplyRequest
    {
        /// <summary>
        /// Заявка наложения
        /// </summary>
        /// <param name="power">Сила ×100, не меньше 0 — проверяет единственный создатель (наложение владельца
        /// <c>ApplyBuff</c>, правило силы баффов); здесь не проверяется</param>
        /// <param name="innate">Врождённый: заменой не снимается (О-53)</param>
        internal BuffApplyRequest(int power, bool innate)
        {
            Power = power;
            Innate = innate;
        }

        /// <summary>Сила ×100, не меньше 0</summary>
        internal int Power { get; }

        /// <summary>Врождённый</summary>
        internal bool Innate { get; }
    }
}
