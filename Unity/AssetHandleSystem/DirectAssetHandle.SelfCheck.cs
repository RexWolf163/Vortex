#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.Unity.AssetHandleSystem
{
    /// <summary>
    /// Самопроверка прямой ссылки: ассет указан и существует. Её замечания добавляет к своим владелец поля
    /// (<see cref="SelfCheckNesting.AddNested"/>).
    /// </summary>
    public sealed partial class DirectAssetHandle<T> : ISelfCheck
    {
        /// <summary>Самопроверка ссылки на ассет</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            if (asset == null)
                issues.Add(new SelfCheckIssue(nameof(asset), SelfCheckIssueKind.Error,
                    $"Ассет ({typeof(T).Name}) не указан или удалён."));
            return issues;
        }
    }
}
#endif
