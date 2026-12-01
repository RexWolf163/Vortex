using UnityEditor;
using UnityEngine;

namespace Vortex.Unity.DataTestsSystem.Controllers
{
    /// <summary>
    /// Локальный id объекта внутри его файла для <see cref="Models.FindingLocation.LocalFileId"/>: у ассета —
    /// id из базы ассетов, у объекта загруженной сцены — id по <see cref="GlobalObjectId"/>.
    /// </summary>
    public static class LocalObjectIds
    {
        /// <summary>
        /// Id объекта в его файле; 0 — не определён (объект сцены, ещё не записанный в файл).
        /// </summary>
        /// <remarks>
        /// Объект экземпляра префаба в сцене получает id по схеме Unity для унаследованных объектов:
        /// <c>(id в исходном префабе ^ id экземпляра) &amp; long.MaxValue</c>.
        /// </remarks>
        public static long Get(Object obj)
        {
            if (EditorUtility.IsPersistent(obj))
                return AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out _, out long localId) ? localId : 0;

            var id = GlobalObjectId.GetGlobalObjectIdSlow(obj);
            return id.targetPrefabId == 0
                ? (long)id.targetObjectId
                : (long)((id.targetObjectId ^ id.targetPrefabId) & long.MaxValue);
        }
    }
}
