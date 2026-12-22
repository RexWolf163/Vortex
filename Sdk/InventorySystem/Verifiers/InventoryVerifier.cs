#if USING_VORTEX_ITEMS
using System;
using System.Collections.Generic;
using Vortex.Sdk.InventorySystem.Model;
using Vortex.Sdk.ItemsSystem.Model;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.InventorySystem.Verifiers
{
    /// <summary>
    /// Правило, решающее, пускать ли предмет в инвентарь. Задаётся полиморфно в наборе инвентаря
    /// (<c>[SerializeReference]</c>): дизайнер выбирает класс, как выбирает класс свойства предмета.
    /// Правило, которого нет в наборе, ничего не ограничивает — безлимит выражается отсутствием,
    /// а не условным числом.
    ///
    /// Инвентарь приходит параметром во все методы: ссылку на него правило не хранит — она не нужна
    /// ни одной операции и замкнула бы цикл в сохранении. Впрочем, верификаторы — настройка и в
    /// сохранение не идут вовсе (в модели инвентаря они хранятся полем, а не свойством).
    /// </summary>
    [Serializable, ClassLabel("$Label")]
    public abstract class InventoryVerifier
    {
        /// <summary>Заголовок элемента в списке верификаторов инспектора — имя конкретного правила.</summary>
        protected string Label => GetType().Name;

        /// <summary>Пустить ли предмет. Инвентарь опрашивает набор и останавливается на первом отказе.</summary>
        public abstract bool CanPlace(Inventory inventory, ItemModel item);

        /// <summary>
        /// Пустить ли все предметы разом — совместная проверка: каждый следующий проверяется с учётом
        /// предыдущих. По умолчанию — каждый по отдельности через <see cref="CanPlace"/>: это верно для
        /// фильтров, чей вердикт зависит только от самого предмета. Правило, которое копит величину по
        /// составу (сумма, лимит по типу), обязано переопределить метод и учесть сумму входящих — иначе
        /// совместная проверка вырождается в поэлементную.
        /// </summary>
        public virtual bool CanPlaceAll(Inventory inventory, IReadOnlyList<ItemModel> items)
        {
            foreach (var item in items)
                if (!CanPlace(inventory, item))
                    return false;
            return true;
        }

        /// <summary>
        /// Предел измеряемой величины для интерфейса. Правила-фильтры, ничего не измеряющие,
        /// отдают 0 — это документированное вырождение, а не сигнальное значение.
        /// </summary>
        public abstract long GetMax(Inventory inventory);

        /// <summary>Текущее значение измеряемой величины на составе. Фильтры отдают 0.</summary>
        public abstract long GetCurrent(Inventory inventory);
    }
}
#endif
