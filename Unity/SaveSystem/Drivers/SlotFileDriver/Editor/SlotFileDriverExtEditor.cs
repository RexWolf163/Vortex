#if UNITY_EDITOR
using UnityEditor;
using Vortex.Core.SaveSystem.Bus;

namespace Vortex.Unity.SaveSystem.Drivers.SlotFileDriver
{
    public sealed partial class SlotFileDriver
    {
        [InitializeOnLoadMethod]
        private static void EditorRegister() => SaveController.SetDriver(Instance);
    }
}
#endif
