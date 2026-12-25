using UnityEngine;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Unity.UI.Misc;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Hits
{
    /// <summary>
    /// Число эффекта (VFX удара и т.п.): выводит <see cref="IntData"/> из хранилища эффекта в <see cref="UIComponent"/>
    /// по паттерну. Данные заливает спаун эффекта (<c>EffectSpawn.SpawnWithData</c>, например
    /// <see cref="HitVfxHandler"/>) до его активации; перечитывается при смене данных и по их изменению
    /// </summary>
    public class EffectNumberHandler : DataStorageView<IntData>
    {
        [SerializeField] private UIComponent value;

        /// <summary>
        /// Паттерн числа для <see cref="string.Format(string, object)"/>
        /// </summary>
        [SerializeField] private string valuePattern = "{0}";

        protected override void OnDataUpdated()
        {
            if (value != null && Data != null)
                value.SetText(string.Format(valuePattern, Data.Value));
        }
    }
}
