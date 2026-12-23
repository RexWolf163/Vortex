#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;
using Entry = Vortex.Sdk.OnlineShopSystem.Presets.OnlineGoodsFinder.Entry;

namespace Vortex.Sdk.OnlineShopSystem.Presets
{
    /// <summary>
    /// Сверка ассета товара с остальными: guid, размещение, соответствие варианта издания своему оригиналу.
    /// </summary>
    internal static class OnlineGoodsAssetCheck
    {
        // У каждого вида замечаний своё поле: по полю отчёт отличает подтверждённое отклонение от остальных
        private const string GuidField = nameof(OnlineGoods.Guid);
        private const string KindField = nameof(OnlineGoods.Kind);
        private const string FolderField = "Folder";
        private const string OriginalField = "Original";

        /// <summary>Дописать замечания о guid и размещении ассета в конец списка</summary>
        /// <param name="goods">Товар или вариант издания; у несохранённого проверяется только наличие guid</param>
        /// <param name="issues">Список, в который дописываются замечания</param>
        internal static void CollectIssues(OnlineGoods goods, List<SelfCheckIssue> issues) =>
            Check(OnlineGoodsFinder.ToEntry(AssetDatabase.GetAssetPath(goods), goods), OnlineGoodsFinder.GetEntries(),
                issues);

        /// <summary>Сверить ассет с остальными</summary>
        /// <param name="entry">Проверяемый ассет</param>
        /// <param name="all">Все ассеты товаров проекта; сам проверяемый может входить</param>
        /// <param name="issues">Список, в который дописываются замечания</param>
        private static void Check(Entry entry, List<Entry> all, List<SelfCheckIssue> issues)
        {
            if (string.IsNullOrEmpty(entry.Guid))
                Add(issues, GuidField, SelfCheckIssueKind.Error, "guid пуст: в каталог товар не попадёт.");
            if (string.IsNullOrEmpty(entry.Path))
                return;

            if (OnlineGoodsFinder.IsInEditorFolder(entry.Path))
            {
                if (OnlineGoodsFinder.IsInResources(entry.Path))
                    Add(issues, FolderField, SelfCheckIssueKind.Error,
                        "ассет лежит и в Editor, и в Resources: в редакторе он попадёт в каталог, а в сборке его не будет. " +
                        "Вариант издания хранить вне Resources.");
                CheckVariant(entry, all, issues);
                return;
            }

            if (!OnlineGoodsFinder.IsInResources(entry.Path))
            {
                Add(issues, FolderField, SelfCheckIssueKind.Warning,
                    "ассет не в папке Resources: в каталог он не попадёт. Вариант издания хранить в папке Editor: иначе его " +
                    "guid с оригиналом не сверяется.");
                return;
            }

            if (string.IsNullOrEmpty(entry.Guid))
                return;
            foreach (var other in all)
                if (other.Path != entry.Path && OnlineGoodsFinder.IsCatalogGoods(other.Path) && other.Guid == entry.Guid)
                    Add(issues, $"{GuidField}[{other.Path}]", SelfCheckIssueKind.Error,
                        $"тот же guid у «{other.Path}»: с двумя такими товарами каталог не загрузится. Новому товару нажмите " +
                        "«Новый guid», у того, что уже продавался, guid не менять.");
        }

        /// <summary>
        /// Сверить вариант издания с товаром, который он подменит. Имя файла у товаров может совпадать, поэтому оригинал —
        /// тот из одноимённых, у кого тот же guid
        /// </summary>
        private static void CheckVariant(Entry variant, List<Entry> all, List<SelfCheckIssue> issues)
        {
            var namesakes = all.FindAll(entry => OnlineGoodsFinder.IsCatalogGoods(entry.Path) &&
                                                 Path.GetFileName(entry.Path) == Path.GetFileName(variant.Path));
            if (namesakes.Count == 0)
            {
                Add(issues, OriginalField, SelfCheckIssueKind.NoContext,
                    "вариант издания сверить не с чем: товара с таким именем файла в Resources нет.");
                return;
            }

            var index = namesakes.FindIndex(entry => entry.Guid == variant.Guid);
            if (index < 0)
            {
                Add(issues, OriginalField, SelfCheckIssueKind.Error,
                    $"guid не тот, что у оригинала («{string.Join("», «", namesakes.ConvertAll(entry => entry.Path))}»): " +
                    "после подмены купившие потеряют права. Сделайте вариант заново — копией своего оригинала.");
                return;
            }

            if (namesakes[index].Kind != variant.Kind)
                Add(issues, KindField, SelfCheckIssueKind.Error,
                    $"вид товара не тот, что у оригинала «{namesakes[index].Path}»: после подмены это будет другой товар.");
        }

        private static void Add(List<SelfCheckIssue> issues, string field, SelfCheckIssueKind kind, string message) =>
            issues.Add(new SelfCheckIssue(field, kind, message));
    }
}
#endif
