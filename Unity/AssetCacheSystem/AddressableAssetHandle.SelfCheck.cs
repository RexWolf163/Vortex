#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.Unity.AssetCacheSystem
{
    /// <summary>
    /// Самопроверка ссылки Addressables: ассет указан и существует. Её замечания добавляет к своим владелец поля
    /// (<see cref="SelfCheckNesting.AddNested"/>). Входит ли ассет в группы Addressables, здесь не проверяется.
    /// </summary>
    public sealed partial class AddressableAssetHandle<T> : ISelfCheck
    {
        /// <summary>Самопроверка ссылки на ассет</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            if (reference == null || reference.editorAsset == null)
                issues.Add(new SelfCheckIssue(nameof(reference), SelfCheckIssueKind.Error,
                    $"Ассет ({typeof(T).Name}) не указан или удалён."));
            return issues;
        }
    }
}
#endif
