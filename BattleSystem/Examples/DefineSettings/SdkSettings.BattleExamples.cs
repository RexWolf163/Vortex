using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Sdk.SdkSettingsSystem.Attribute;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.SdkSettingsSystem
{
    public partial class SdkSettings
    {
        /// <summary>
        /// Тумблер кода-примера боевой системы (BattleSystem/Examples): управляет define-символом
        /// USING_VORTEX_EXAMPLES_BATTLE. Пример — образец-вариант слоя проекта поверх BattleImpactRules и
        /// BattleTraits; пакеты слоя 3 от него не зависят.
        /// Раздел ExampleCode — тумблеры кодов-примеров, по одному на пример.
        /// Файл компилируется в сборку SdkSettings (через asmref), а не в сборку примера — поэтому тумблер
        /// доступен и при выключенном примере, чью сборку define-символ вырезает целиком.
        /// Имя поля — часть формата ассета.
        /// </summary>
        [SerializeField, ToggleButton(isSingleButton: true)] [DefineSymbol("USING_VORTEX_EXAMPLES_BATTLE")]
        [FoldoutGroup("ExampleCode", 1000)]
        private bool battleExamples;
    }
}
