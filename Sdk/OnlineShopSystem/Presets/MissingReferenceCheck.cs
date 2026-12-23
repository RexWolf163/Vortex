#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using Vortex.Unity.DataTestsSystem.SelfCheck;
using Object = UnityEngine.Object;

namespace Vortex.Sdk.OnlineShopSystem.Presets
{
    /// <summary>
    /// Замечания об утраченных классах в полях <c>[SerializeReference]</c> ассета: класс удалён, переименован или
    /// перенесён. Само поле при этом читается как незаданное.
    /// </summary>
    /// <remarks>
    /// Unity называет утраченный класс, но не поле, в котором он стоял. Насколько это серьёзно, решает владелец ассета.
    /// </remarks>
    internal static class MissingReferenceCheck
    {
        /// <summary>Дописать в конец списка по замечанию на каждый утраченный класс</summary>
        /// <param name="asset">Проверяемый ассет</param>
        /// <param name="kind">Вид замечаний</param>
        /// <param name="issues">Список, в который дописываются замечания</param>
        internal static void Collect(Object asset, SelfCheckIssueKind kind, List<SelfCheckIssue> issues)
        {
            if (!SerializationUtility.HasManagedReferencesWithMissingTypes(asset))
                return;

            // Поле — с номером записи: по полю отчёт отличает подтверждённое отклонение от остальных замечаний
            foreach (var missing in SerializationUtility.GetManagedReferencesWithMissingTypes(asset))
                issues.Add(new SelfCheckIssue($"references[{missing.referenceId}]", kind,
                    $"утрачен класс {missing.namespaceName}.{missing.className} ({missing.assemblyName}). Верните класс " +
                    "или, если он переименован, отметьте новый атрибутом [MovedFrom]. Убран намеренно — очистите запись: " +
                    $"{nameof(SerializationUtility)}." +
                    $"{nameof(SerializationUtility.ClearAllManagedReferencesWithMissingTypes)}."));
        }
    }
}
#endif
