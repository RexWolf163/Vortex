using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.Unity.Components.UiComponentDashboardSystem
{
    /// <summary>
    /// Сериализованная привязка корня сложного UI-элемента: индекс его <see cref="UIComponent"/> без поддеревьев
    /// вложенных дашбордов, вложенные дашборды первого уровня и режим порядка групп на панели. В рантайме ничего
    /// не делает; панель управления — редакторская часть (<c>UiComponentDashboardExtEditor</c>).
    /// </summary>
    public partial class UiComponentDashboard : MonoBehaviour
    {
        /// <summary>
        /// <see cref="UIComponent"/> поддерева, корень включительно, без поддеревьев вложенных дашбордов.
        /// Пишет только <c>Scan</c> в редакторе.
        /// </summary>
        [SerializeField, HideInInspector] private UIComponent[] index = new UIComponent[0];

        /// <summary>Вложенные дашборды первого уровня. Пишет только <c>Scan</c> в редакторе.</summary>
        [SerializeField, HideInInspector] private UiComponentDashboard[] nested = new UiComponentDashboard[0];

        // CS0414: в сборке плеера поле не читается — его читает только редакторская панель.
#pragma warning disable CS0414
        /// <summary>Порядок, в котором панель выводит группы.</summary>
        [SerializeField, LabelText("Сортировка групп"), PropertyOrder(2), ShowIf("IsSingleSelection")]
        private DashboardSortMode sortMode = DashboardSortMode.Hierarchy;
#pragma warning restore CS0414
    }
}
