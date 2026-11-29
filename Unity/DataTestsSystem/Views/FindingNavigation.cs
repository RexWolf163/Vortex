using UnityEditor;
using UnityEngine;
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
        /// загружается из файла (префаб, ассет). Для сцен выделяется сам файл сцены.
        /// </summary>
        public static void Ping(FindingLocation location)
        {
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
