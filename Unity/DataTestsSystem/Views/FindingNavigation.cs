using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.Unity.DataTestsSystem.Views
{
    /// <summary>
    /// Переход из окна отчёта к ассетам: подсветка в Project, выделение объекта внутри файла, открытие.
    /// </summary>
    internal static class FindingNavigation
    {
        /// <summary>
        /// Подсветить файл находки и выделить объект по <see cref="FindingLocation.LocalFileId"/>, если он
        /// загружается из файла (префаб, ассет). В открытой сцене выделяется объект в иерархии, в закрытой —
        /// сам файл сцены.
        /// </summary>
        public static void Ping(FindingLocation location)
        {
            var sceneObject = FindSceneObject(location);
            if (sceneObject != null)
            {
                EditorGUIUtility.PingObject(sceneObject);
                Selection.activeObject = sceneObject;
                return;
            }

            var main = AssetDatabase.LoadMainAssetAtPath(location.AssetPath);
            if (main == null)
                return;

            EditorGUIUtility.PingObject(main);
            Selection.activeObject = FindLocalObject(location) ?? main;
        }

        /// <summary>
        /// Открыть файл находки (префаб — в режиме префаба, сцену — в редакторе, текст — во внешнем редакторе
        /// на строке <see cref="FindingLocation.Line"/>, если она известна).
        /// </summary>
        public static void Open(FindingLocation location)
        {
            var main = AssetDatabase.LoadMainAssetAtPath(location.AssetPath);
            if (main == null)
                return;
            if (location.Line > 0)
                AssetDatabase.OpenAsset(main, location.Line);
            else
                AssetDatabase.OpenAsset(main);
        }

        /// <summary>Подсветить ассет по пути.</summary>
        public static void PingPath(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                return;
            var asset = AssetDatabase.LoadMainAssetAtPath(assetPath);
            if (asset == null)
                return;
            EditorGUIUtility.PingObject(asset);
            Selection.activeObject = asset;
        }

        // Объект открытой сцены по LocalFileId: id считается так же, как при проверке (LocalObjectIds)
        private static GameObject FindSceneObject(FindingLocation location)
        {
            if (location.LocalFileId == 0 || !location.AssetPath.EndsWith(".unity"))
                return null;

            var scene = SceneManager.GetSceneByPath(location.AssetPath);
            if (!scene.IsValid() || !scene.isLoaded)
                return null;

            foreach (var root in scene.GetRootGameObjects())
            foreach (var component in root.GetComponentsInChildren<Component>(true))
                if (component != null && LocalObjectIds.Get(component) == location.LocalFileId)
                    return component.gameObject;

            return null;
        }

        private static Object FindLocalObject(FindingLocation location)
        {
            if (location.LocalFileId == 0 || location.AssetPath.EndsWith(".unity"))
                return null;

            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(location.AssetPath))
            {
                if (obj == null || !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out _, out long localId))
                    continue;
                if (localId != location.LocalFileId)
                    continue;
                return obj is Component component ? component.gameObject : obj;
            }

            return null;
        }
    }
}
