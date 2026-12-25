using Vortex.BattleSystem.Examples.BattleUi.Config;
using Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Common;
using UnityEngine;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.System.Abstractions;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.UIComponents;
using Vortex.Unity.UI.UIComponents.Attributes;
using Vortex.Unity.UI.UIComponents.Parts;

namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// Иконка баффа из хранилища (<see cref="TraitInstance"/>) в графику <see cref="UIComponent"/> под номером
    /// <see cref="position"/>.
    /// <list type="bullet">
    /// <item>Бафф есть в списке переопределений этого view (<see cref="overrides"/>) — его иконка; иначе — из держателя
    /// иконок боя (<see cref="BattleIconsHandler.TryGetBuff"/>).</item>
    /// <item>Иконки нет нигде — графика очищается.</item>
    /// </list>
    /// </summary>
    public class BuffView : MonoBehaviour
    {
        /// <summary>
        /// Хранилище с баффом
        /// </summary>
        [SerializeField, ClassFilter(typeof(IDataStorage)), AutoLink]
        private MonoBehaviour source;

        [SerializeField] private UIComponent icon;

        /// <summary>
        /// Номер графики в компоненте
        /// </summary>
        [SerializeField, UIComponentLink(typeof(UIComponentGraphic), "icon")]
        private int position;

        /// <summary>
        /// Иконки этого view поверх общих: бафф из списка берёт иконку отсюда. Пусто — только общие иконки
        /// </summary>
        [SerializeField] private BuffIconBinder.Bind[] overrides = new BuffIconBinder.Bind[0];

        private IDataStorage Storage => (IDataStorage)source;

        private void OnEnable()
        {
            Storage.OnUpdateLink += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            Storage.OnUpdateLink -= Refresh;
            icon.SetSprite((Sprite)null, position);
        }

        private void Refresh()
        {
            var buff = Storage.GetData<TraitInstance>();
            icon.SetSprite(buff == null ? null : GetIcon(buff.PresetId), position);
        }

        /// <summary>
        /// Иконка баффа: из переопределений, иначе общая; нет — <c>null</c>
        /// </summary>
        private Sprite GetIcon(string buffId)
        {
            foreach (var bind in overrides)
                if (bind.Id == buffId && bind.Icon != null)
                    return bind.Icon;
            return BattleIconsHandler.TryGetBuff(buffId, out var common) ? common : null;
        }
    }
}
