#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;
using Vortex.Sdk.OnlineShopSystem.Presets;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.Sdk.OnlineShopSystem.Providers
{
    /// <summary>
    /// Редакторная часть: самопроверка таблицы товаров.
    /// </summary>
    public abstract partial class OnlineShopProvider : ISelfCheck
    {
        /// <summary>
        /// Самопроверка таблицы. Провайдер, у которого есть свои настройки, переопределяет её и добавляет свои замечания к
        /// этим
        /// </summary>
        public virtual IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            var catalog = OnlineGoodsFinder.GetCatalogGoods();
            for (var i = 0; i < goods.Length; i++)
                CheckEntry($"{nameof(goods)}[{i}]", goods[i], catalog, issues);

            foreach (var item in catalog)
                if (FindFirst(item.Guid) == null &&!item.HiddenInShowcase && !IsAccessFixed(item))
                    issues.Add(new SelfCheckIssue($"{nameof(goods)}[{item.name}]", SelfCheckIssueKind.Warning,
                        $"товара «{item.name}» нет в таблице: в этом издании он не продаётся."));
            return issues;
        }

        private void CheckEntry(string path, GoodsPlatformEntry entry, List<OnlineGoods> catalog,
            List<SelfCheckIssue> issues)
        {
            var item = catalog.Find(candidate => candidate.Guid == entry.ItemGuid);
            var guidPath = $"{path}.{nameof(entry.ItemGuid)}";
            if (string.IsNullOrEmpty(entry.ItemGuid))
                issues.Add(new SelfCheckIssue(guidPath, SelfCheckIssueKind.Error, "товар не выбран."));
            else if (FindFirst(entry.ItemGuid) != entry)
                issues.Add(CheckExtra(guidPath, entry));
            else if (item == null)
                issues.Add(new SelfCheckIssue(guidPath, SelfCheckIssueKind.Error,
                    $"товара «{entry.ItemGuid}» нет в каталоге: платежи по нему не принимаются и не подтверждаются."));

            var idPath = $"{path}.{nameof(entry.PlatformId)}";
            if (!string.IsNullOrEmpty(entry.PlatformId))
            {
                if (!string.IsNullOrEmpty(entry.ItemGuid) && IsIdTaken(entry))
                    issues.Add(new SelfCheckIssue(idPath, SelfCheckIssueKind.Error,
                        $"id «{entry.PlatformId}» уже стоит в строке выше у другого товара: этот не продаётся."));
                return;
            }

            if (item == null || !IsAccessFixed(item))
                issues.Add(new SelfCheckIssue(idPath, SelfCheckIssueKind.Error,
                    "id на площадке не заполнен: товар нельзя купить, а оплаченный — опознать."));
        }

        /// <summary>Замечание о лишней строке товара: она нужна, только если хранит его прежний id</summary>
        private SelfCheckIssue CheckExtra(string path, GoodsPlatformEntry entry)
        {
            if (string.IsNullOrEmpty(entry.PlatformId) ||
                entry.PlatformId == FindFirst(entry.ItemGuid).PlatformId)
                return new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                    "товар уже есть в таблице выше: эта строка ничего не добавляет.");

            return FindItemGuid(entry.PlatformId) == entry.ItemGuid
                ? new SelfCheckIssue(path, SelfCheckIssueKind.Warning,
                    "товар уже есть в таблице выше, продаётся он по той строке. Эта только опознаёт прежние платежи по id " +
                    $"«{entry.PlatformId}».")
                : new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                    $"id «{entry.PlatformId}» теперь у другого товара: прежние платежи по нему достанутся тому.");
        }

        /// <summary>Доступность товара задана настройкой: оплата ему не нужна</summary>
        private static bool IsAccessFixed(OnlineGoods item) =>
            item is PermanentsGoods { OverrideMode: not GoodsOverride.None };
    }
}
#endif
