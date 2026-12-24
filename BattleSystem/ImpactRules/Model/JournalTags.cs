namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Системные теги журнала кадра — единственные теги, которые основа толкует. Тег — открытый строковый ключ:
    /// потребители добавляют свои теги в словарь тегов настроек основы, основа сравнивает теги только на равенство,
    /// порядково. Значения сохраняются в пресетах — не менять.
    /// </summary>
    public static class JournalTags
    {
        /// <summary>
        /// Переход исполнен: капсула корня «наложение», «снятие», «отключение» или «включение» исполнилась (до логик
        /// исполнителя); без него делегат членство не меняет. Добавляет только основа
        /// </summary>
        public const string TransitionExecuted = "base.tag.transition.executed";

        /// <summary>
        /// Запрещаю переход: отказ наложению или снятию. Добавляет защита своей записью в журнале корневого кадра корня
        /// перехода; отозвать нельзя, автор записи — след отказа
        /// </summary>
        public const string ForbidTransition = "base.tag.transition.forbid";

        /// <summary>
        /// Данные постановщика: запись из данных исполнителя постановки, раньше записей логик. Добавляет только основа
        /// </summary>
        public const string PlacementData = "base.tag.placement.data";

        /// <summary>
        /// Вид расчёта: первая запись журнала каждого кадра, содержимое —
        /// <see cref="Vortex.BattleSystem.ImpactRules.Model.Enums.CalculationKind"/>: бой или превью. Добавляет только
        /// основа
        /// </summary>
        public const string CalculationKind = "base.tag.calculation.kind";

        /// <summary>
        /// Эффекты исполнены: капсула кадра эффектов наложения или снятия пропустила переход к логикам. Добавляет только
        /// основа — в журнал корневого кадра корня перехода
        /// </summary>
        public const string EffectsExecuted = "base.tag.effects.executed";

        /// <summary>Системные теги, которые добавляет только основа — логикам они запрещены</summary>
        public static readonly System.Collections.Generic.IReadOnlyList<string> BaseOnlyTags =
            System.Array.AsReadOnly(new[] { TransitionExecuted, PlacementData, EffectsExecuted, CalculationKind });

        /// <summary>
        /// Системные теги основы — неизменяемые записи словаря тегов: теги только основы и «запрещаю переход» (его
        /// добавляет защита). Объявлен после тегов только основы: статические поля инициализируются в порядке текста
        /// </summary>
        public static readonly System.Collections.Generic.IReadOnlyList<string> SystemTags = BuildSystemTags();

        /// <summary>Тег — системный тег основы (порядковое сравнение)</summary>
        /// <param name="tag">Тег</param>
        public static bool IsSystem(string tag) => Contains(SystemTags, tag);

        /// <summary>Тег добавляет только основа: логикам он запрещён</summary>
        /// <param name="tag">Тег</param>
        public static bool IsBaseOnly(string tag) => Contains(BaseOnlyTags, tag);

        private static System.Collections.Generic.IReadOnlyList<string> BuildSystemTags()
        {
            var tags = new System.Collections.Generic.List<string>(BaseOnlyTags) { ForbidTransition };
            return tags.AsReadOnly();
        }

        private static bool Contains(System.Collections.Generic.IReadOnlyList<string> tags, string tag)
        {
            foreach (var known in tags)
                if (string.Equals(known, tag, System.StringComparison.Ordinal))
                    return true;
            return false;
        }
    }
}
