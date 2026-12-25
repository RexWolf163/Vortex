#if UNITY_EDITOR
using UnityEditor;
using Vortex.BattleSystem.Examples.BattleUi.Config;
using Vortex.Unity.EditorTools;

namespace Vortex.BattleSystem.Examples.BattleUi.Editor
{
    /// <summary>
    /// Пункты меню для поиска ассетов настроек показа боя
    /// </summary>
    public static class BattleUiMenuController
    {
        [MenuItem("Assets/Find Configs/Battle UI")]
        private static void FindBattleUiSettings() =>
            Selection.activeObject = AssetFinder.FindAsset<BattleSystemBattleUiSettings>();

        [MenuItem("Assets/Find Configs/Battle Grammar")]
        private static void FindBattleGrammarSettings() =>
            Selection.activeObject = AssetFinder.FindAsset<BattleGrammarSettings>();
    }
}
#endif
