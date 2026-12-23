using System;
using System.Collections.Generic;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Sdk.ShopSystem.Model.Logics;

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Правила годности товара: находит нарушения, из-за которых оплаченное нельзя выдать. Состав и потолок — правила и
    /// для самопроверки ассета, и для игры; предметы логик — только для игры.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Только находит: в лог не пишет, товар не меняет и из каталога не убирает.</item>
    /// <item>В набор (<see cref="BundleDelivery"/>) заходит на любую глубину: пустой набор и набор с незаданным элементом
    /// магазин не выдаёт, а на наборе, вложенном в самого себя, его проверка и выдача не заканчиваются.</item>
    /// </list>
    /// </remarks>
    internal static class OnlineGoodsRules
    {
        /// <summary>Логика выдачи и её место в товаре</summary>
        internal readonly struct LogicEntry
        {
            internal LogicEntry(string path, DeliveryLogic logic, bool isCycle)
            {
                Path = path;
                Logic = logic;
                IsCycle = isCycle;
            }

            /// <summary>Путь от товара</summary>
            internal string Path { get; }

            /// <summary>Логика; <c>null</c> — место не заполнено или класс логики утрачен</summary>
            internal DeliveryLogic Logic { get; }

            /// <summary>Набор лежит внутри самого себя: его состав второй раз не перечисляется</summary>
            internal bool IsCycle { get; }
        }

        /// <summary>
        /// Дописать нарушения состава и потолка в конец списка. Собственные настройки логик выдачи (например, выбран ли
        /// предмет) не проверяются: в редакторе о них сообщает самопроверка логики, в игре —
        /// <see cref="CollectItemProblems"/>
        /// </summary>
        /// <param name="goods">Товар каталога</param>
        /// <param name="logics">Логики этого товара (<see cref="GetLogics"/>)</param>
        /// <param name="problems">Список, в который дописываются нарушения</param>
        /// <exception cref="ArgumentOutOfRangeException">Вид товара без правил</exception>
        internal static void CollectProblems(OnlineGoods goods, List<LogicEntry> logics, List<GoodsProblem> problems)
        {
            switch (goods)
            {
                case ConsumeGoods:
                    if (goods.Components.Count == 0)
                        problems.Add(new GoodsProblem(nameof(OnlineGoods.Components),
                            "у расходника нет ни одного компонента — игрок заплатит и ничего не получит."));
                    break;
                case PermanentsGoods permanent:
                    if (permanent.UsesLimit < 1)
                        problems.Add(new GoodsProblem(nameof(PermanentsGoods.UsesLimit),
                            $"потолок применений {permanent.UsesLimit}, а должен быть не меньше 1."));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(goods), goods.GetType().Name, "Вид товара без правил.");
            }

            foreach (var entry in logics)
                if (entry.Logic == null)
                    problems.Add(new GoodsProblem(entry.Path, "логика выдачи не задана или её класс утрачен."));
                else if (entry.IsCycle)
                    problems.Add(new GoodsProblem(entry.Path, "набор вложен в самого себя."));
                else if (entry.Logic is BundleDelivery { Items: { Count: 0 } })
                    problems.Add(new GoodsProblem(entry.Path, "набор пуст — выдавать нечего."));
        }

        /// <summary>
        /// Дописать нарушения предметов, которые выдают логики: предмет не выбран или его нет в базе. Такой предмет
        /// инвентарь принимает пустым, и купленное пропало бы. Нужна загруженная база
        /// </summary>
        /// <param name="logics">Логики товара (<see cref="GetLogics"/>)</param>
        /// <param name="problems">Список, в который дописываются нарушения</param>
        internal static void CollectItemProblems(List<LogicEntry> logics, List<GoodsProblem> problems)
        {
            foreach (var entry in logics)
            {
                // null — логика выдаёт не предмет
                var item = entry.Logic?.GetItemGuid();
                if (item == null)
                    continue;

                if (item.Length == 0)
                    problems.Add(new GoodsProblem(entry.Path, "предмет не выбран."));
                else if (!Database.TestRecord(item))
                    problems.Add(new GoodsProblem(entry.Path, $"предмета «{item}» нет в базе."));
            }
        }

        /// <summary>Все логики товара по порядку, вместе с составом наборов на любой глубине</summary>
        /// <param name="goods">Товар каталога</param>
        internal static List<LogicEntry> GetLogics(OnlineGoods goods)
        {
            var entries = new List<LogicEntry>();
            CollectLogics(goods.Components, nameof(OnlineGoods.Components), new List<BundleDelivery>(), entries);
            return entries;
        }

        /// <param name="logics">Компоненты товара или состав набора</param>
        /// <param name="path">Путь списка от товара</param>
        /// <param name="parents">
        /// Наборы, внутри которых лежит список. Именно они, а не все встреченные: один набор в двух местах — не цикл.
        /// </param>
        /// <param name="entries">Список, в который дописываются логики</param>
        private static void CollectLogics(IReadOnlyList<DeliveryLogic> logics, string path, List<BundleDelivery> parents,
            List<LogicEntry> entries)
        {
            for (var i = 0; i < logics.Count; i++)
            {
                var itemPath = $"{path}[{i}]";
                var bundle = logics[i] as BundleDelivery;
                var isCycle = bundle != null && parents.Contains(bundle);
                entries.Add(new LogicEntry(itemPath, logics[i], isCycle));
                if (bundle == null || isCycle)
                    continue;

                parents.Add(bundle);
                CollectLogics(bundle.Items, $"{itemPath}.{nameof(BundleDelivery.Items)}", parents, entries);
                parents.RemoveAt(parents.Count - 1);
            }
        }
    }
}
