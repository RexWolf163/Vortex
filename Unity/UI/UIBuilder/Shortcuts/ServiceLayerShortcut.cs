using System.Linq;
using UnityEditor;
using Vortex.Unity.EditorTools.HierarchyTools;

namespace Vortex.Unity.UI.UIBuilder.Shortcuts
{
    /// <summary>
    /// Ctrl+Alt+W (<c>Tools/Vortex/UI/Add Service Layer</c>) — в каждый выделенный объект сцены или открытого префаба добавить
    /// пустой дочерний слой <c>[Service]</c>: первым в иерархии, в нулевой точке, на обычном Transform
    /// (RectTransform снимается). Повторный вызов создаёт ещё один слой. Новые слои выделяются; отмена — одним
    /// шагом Undo. Ассеты в Project window не затрагиваются.
    /// </summary>
    public static class ServiceLayerShortcut
    {
        private const string MenuPath = "Tools/Vortex/UI/Add Service Layer %&w";
        private const string LayerName = "[Service]";

        [MenuItem(MenuPath)]
        private static void AddLayer() =>
            HierarchyLayers.AddLayersToTargets(parent => HierarchyLayers.CreateLayer(parent, LayerName));

        [MenuItem(MenuPath, true)]
        private static bool CanAddLayer() => HierarchyLayers.Targets().Any();
    }
}
