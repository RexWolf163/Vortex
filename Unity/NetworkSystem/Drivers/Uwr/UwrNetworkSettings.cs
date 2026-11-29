using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.NetworkSystem.Config;

namespace Vortex.Unity.NetworkSystem.Drivers.Uwr
{
    /// <summary>
    /// Настройки драйвера UnityWebRequest: общие настройки связи (база) плюс лимит редиректов — сколько
    /// переходов транспорт выполняет сам за одну попытку.
    /// </summary>
    /// <remarks>
    /// Только данные. Где лимит применяется, а где нет (WebGL), и запрет переходов для отдельной попытки —
    /// дело драйвера.
    /// </remarks>
    public sealed class UwrNetworkSettings : NetworkSettingsAsset
    {
        private const string TransportGroup = "Транспорт UnityWebRequest";

        [BoxGroup(TransportGroup)]
        [SerializeField, Tooltip("Сколько переходов (редиректов) транспорт выполняет сам за одну попытку, " +
                                 "не меньше 0. На WebGL не применяется: браузер использует свой лимит.")]
        private int redirectLimit = 32;

        /// <summary>Лимит редиректов одной попытки.</summary>
        internal int RedirectLimit => redirectLimit;
    }
}
