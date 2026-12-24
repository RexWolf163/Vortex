#if USING_VORTEX_ITEMS && USING_VORTEX_EXAMPLES_BATTLE
namespace Vortex.Sdk.ItemsSystem.Model
{
    /// <summary>
    /// Категории предметов инвентаря игрока. Файл входит в сборку предметов: набор категорий расширяется только внутри
    /// неё.
    /// </summary>
    public partial class ItemCategory
    {
        /// <summary>Валюта: ею платят</summary>
        public static readonly ItemCategory Currency = new(nameof(Currency), 100);

        /// <summary>Ресурс: копится и тратится на развитие героев</summary>
        public static readonly ItemCategory Resource = new(nameof(Resource), 110);
    }
}
#endif
