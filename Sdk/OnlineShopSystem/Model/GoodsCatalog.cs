using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Каталог: все товары модуля списком и по guid. Наполняется один раз за запуск, на этапе загрузки; до этого пуст.
    /// </summary>
    /// <remarks>
    /// Товар с ошибкой настройки остаётся в каталоге (<see cref="IsBroken"/>): иначе право на уже купленный товар стало бы
    /// правом на незнакомый. Не попадает только товар без guid: права на него быть не может.
    /// </remarks>
    internal sealed class GoodsCatalog
    {
        private const string LogTag = "[OnlineShop]";

        private Dictionary<string, OnlineGoods> _index = new();
        private HashSet<string> _broken = new();

        /// <summary>Все товары, включая скрытые с витрины, в том порядке, в котором их передали при наполнении</summary>
        internal IReadOnlyList<OnlineGoods> Items { get; private set; } =
            new ReadOnlyCollection<OnlineGoods>(new OnlineGoods[0]);

        /// <summary>Каталог наполнен; пустой набор товаров — тоже наполнение</summary>
        internal bool IsFilled { get; private set; }

        /// <summary>Товар по guid; <c>null</c> — такого нет или каталог ещё не наполнен</summary>
        /// <param name="itemGuid">Guid товара</param>
        internal OnlineGoods Find(string itemGuid) => _index.TryGetValue(itemGuid, out var goods) ? goods : null;

        /// <summary>
        /// Товар каталога настроен с ошибкой (<see cref="OnlineGoodsRules"/>): продавать и выдавать его нельзя. Определяется
        /// при наполнении и за запуск не меняется
        /// </summary>
        /// <param name="itemGuid">Guid товара</param>
        internal bool IsBroken(string itemGuid) => _broken.Contains(itemGuid);

        /// <summary>
        /// Наполнить каталог. Товар без guid пропускается с ошибкой в лог: остальные из-за него не теряются. О товаре с
        /// ошибкой настройки — тоже ошибка в лог. Все проверки — до первого изменения: после исключения каталог прежний.
        /// База к этому времени загружена: по ней проверяются предметы товаров
        /// </summary>
        /// <param name="goods">Товары; список копируется</param>
        /// <exception cref="ArgumentNullException">Списка нет</exception>
        /// <exception cref="ArgumentException">Товар не задан или guid повторяется</exception>
        /// <exception cref="InvalidOperationException">Каталог уже наполнен</exception>
        internal void Fill(IReadOnlyList<OnlineGoods> goods)
        {
            if (goods == null)
                throw new ArgumentNullException(nameof(goods), "Каталог: списка товаров нет.");
            if (IsFilled)
                throw new InvalidOperationException("Каталог уже наполнен.");

            var items = new List<OnlineGoods>(goods.Count);
            var index = new Dictionary<string, OnlineGoods>(goods.Count);
            var broken = new HashSet<string>();
            var problems = new List<GoodsProblem>();
            for (var i = 0; i < goods.Count; i++)
            {
                var item = goods[i];
                if (item == null)
                    throw new ArgumentException($"Каталог: товар №{i} не задан.", nameof(goods));
                if (string.IsNullOrEmpty(item.Guid))
                {
                    Debug.LogError($"{LogTag} Каталог: товар «{item.name}» без guid пропущен, купить и получить его нельзя.",
                        item);
                    continue;
                }

                if (!index.TryAdd(item.Guid, item))
                    throw new ArgumentException($"Каталог: guid «{item.Guid}» у двух товаров — «{index[item.Guid].name}» и " +
                                                $"«{item.name}». Пути назовёт самопроверка этих ассетов.", nameof(goods));

                items.Add(item);

                problems.Clear();
                var logics = OnlineGoodsRules.GetLogics(item);
                OnlineGoodsRules.CollectProblems(item, logics, problems);
                OnlineGoodsRules.CollectItemProblems(logics, problems);
                if (problems.Count == 0)
                    continue;

                broken.Add(item.Guid);
                foreach (var problem in problems)
                    Debug.LogError($"{LogTag} Каталог: товар «{item.name}» настроен с ошибкой, продать и выдать его нельзя. " +
                                   $"{problem.Path}: {problem.Message}", item);
            }

            _index = index;
            _broken = broken;
            Items = new ReadOnlyCollection<OnlineGoods>(items);
            IsFilled = true;
        }
    }
}
