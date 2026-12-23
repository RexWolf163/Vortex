using UnityEngine;
using Vortex.Sdk.SdkSettingsSystem.Attribute;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.SdkSettingsSystem
{
    public partial class SdkSettings
    {
        /// <summary>
        /// Тумблер боевой системы (BattleImpactRules и BattleTraits): управляет define-символом USING_VORTEX_BATTLE_IMPACTS.
        /// Без символа сборки основы и черт вырезаются целиком; при включении редактор сам создаёт их ассеты настроек
        /// (маркер CoreAssets).
        /// Файл компилируется в сборку SdkSettings (через asmref), а не в сборку основы — поэтому тумблер доступен и
        /// при выключенном бое, чью сборку define-символ вырезает целиком.
        /// Имя поля — часть формата ассета.
        /// </summary>
        [SerializeField, ToggleButton(isSingleButton: true)] [DefineSymbol("USING_VORTEX_BATTLE_IMPACTS")]
        private bool battleImpacts;
    }
}
