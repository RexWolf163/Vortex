namespace Vortex.BattleSystem.Examples.Vocabulary
{
    /// <summary>
    /// Метки журнала кадра образца — открытые ключи, дополняющие системные теги основы. Каждая метка должна стоять
    /// строкой в словаре тегов настроек основы (BattleSystemImpactRulesSettings). Сравнение — порядковое (Ordinal).
    /// Значения сохраняются в пресетах — не менять; новые метки дописывают пакеты образца по мере появления.
    /// </summary>
    /// <remarks>
    /// Метки <c>ability.*</c> стоят в журнале кадра предрасчёта. Метки <c>hit.*</c> — в журнале кадра удара;
    /// <see cref="HitCritShift"/> бывает ещё и в запросе предрасчёта. <see cref="ChanceEvent"/> бывает в журнале любого
    /// кадра пробы — расчёта действия без последствий; в бою её нет. У метки один смысл содержимого; содержимое для
    /// основы непрозрачно, поэтому чужое содержимое под своей меткой отвергает читатель. Одна запись несёт одну метку
    /// образца.
    /// </remarks>
    public static class ExampleJournalTags
    {
        /// <summary>Часть цены: ресурс, сумма и сколько его доступно к трате</summary>
        public const string AbilityPrice = "ability.price";

        /// <summary>
        /// Влияние черты любой пешки на цену: ресурс, проценты и единицы. Писать до ответа о доступности — реакцией с
        /// приоритетом строго выше 400
        /// </summary>
        public const string AbilityPriceShift = "ability.price.shift";

        /// <summary>
        /// Запрет применения от черты любой пешки. Содержимое — непустая строка, ключ причины. Писать до ответа о
        /// доступности — реакцией с приоритетом строго выше 400
        /// </summary>
        public const string AbilityForbidden = "ability.forbidden";

        /// <summary>Ответ «можно»: итог цены по каждому ресурсу. На кадр — один ответ: «можно» или «нельзя»</summary>
        public const string AbilityAllowed = "ability.allowed";

        /// <summary>Ответ «нельзя»: причина и итог цены по каждому ресурсу</summary>
        public const string AbilityRefused = "ability.refused";

        /// <summary>Случайные цели применения, выбранные после ответа «можно»; в пробе — все возможные</summary>
        public const string AbilityRandomTargets = "ability.targets.random";

        /// <summary>
        /// Доля случайного вида цели: вид, сколько целей выбирается и из скольких возможных — два числа, не процент.
        /// Только в пробе, по записи на вид; если выбираются все возможные, записи нет. Числа пробы по каждой цели
        /// полные: учитывать ли долю, решает читающая логика
        /// </summary>
        public const string AbilityRandomShare = "ability.targets.random.share";

        /// <summary>
        /// Число запроса предрасчёта: удары, цели и шансы способности, если применить её сейчас. Урон и лечение
        /// показывает проба
        /// </summary>
        public const string AbilityForecast = "ability.forecast";

        /// <summary>
        /// След вклада в силу удара по цели: добавка к доле обычной атаки, проценты. Пишет только сам удар; на урон запись
        /// не действует, запись чужого автора — ошибка. Черта меняет урон модификатором
        /// </summary>
        public const string HitPower = "hit.power";

        /// <summary>
        /// След вклада в шанс крита удара, процентные пункты. Пишет, как и <see cref="HitPower"/>, только сам удар. Черта
        /// меняет шанс крита модификатором
        /// </summary>
        public const string HitCritShift = "hit.crit-shift";

        /// <summary>
        /// Удар попал. Содержимое — цель. Исходы удара — эту метку, <see cref="HitEvaded"/>, <see cref="HitCrit"/> и
        /// <see cref="HitDealt"/> — пишет только сама способность: запись чужого автора — ошибка
        /// </summary>
        public const string HitLanded = "hit.landed";

        /// <summary>Цель увернулась от удара. Содержимое — цель</summary>
        public const string HitEvaded = "hit.evaded";

        /// <summary>Удар попал критом. Содержимое — цель</summary>
        public const string HitCrit = "hit.crit";

        /// <summary>
        /// Здоровье, снятое ударом: цель, снятое и смертелен ли удар. Пишет реакция с приоритетом 200: менять урон можно
        /// только строго выше 200, читать эту метку — строго ниже
        /// </summary>
        public const string HitDealt = "hit.dealt";

        /// <summary>
        /// Событие с шансом, которое проба не исполнила: цель, показатель, шанс в процентах, бафф и величина, если
        /// событие произойдёт; бафф и величина бывают пусты. Только в пробе, в журнале кадра, где событие случилось бы.
        /// Шанс больше 0; у наложения и снятия баффа он бывает 100 и больше — проба баффы не меняет
        /// </summary>
        public const string ChanceEvent = "chance.event";
    }
}
