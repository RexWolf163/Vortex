using System;
using System.Collections.Generic;
using UnityEditor;

namespace Vortex.Unity.DataTestsSystem.Yaml
{
    /// <summary>
    /// GUID ассета → путь, с кэшем на прогон. Встроенные ресурсы Unity (<c>Library/unity default resources</c>,
    /// <c>Resources/unity_builtin_extra</c>) считаются существующими.
    /// </summary>
    public sealed class AssetGuidResolver
    {
        private const string BuiltinDefault = "Library/unity default resources";
        private const string BuiltinExtra = "Resources/unity_builtin_extra";

        private readonly Dictionary<string, string> _paths = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>GUID из 32 hex-символов.</summary>
        public static bool IsGuid(string value)
        {
            if (value == null || value.Length != 32)
                return false;
            foreach (var c in value)
                if (!Uri.IsHexDigit(c))
                    return false;
            return true;
        }

        /// <summary>
        /// Путь существующего ассета; false — GUID не известен проекту или файл удалён.
        /// </summary>
        public bool TryResolve(string guid, out string path)
        {
            if (!_paths.TryGetValue(guid, out path))
            {
                path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(path) && !IsBuiltin(path) && !AssetDatabase.AssetPathExists(path))
                    path = string.Empty;
                _paths[guid] = path;
            }

            return !string.IsNullOrEmpty(path);
        }

        private static bool IsBuiltin(string path) =>
            path.StartsWith(BuiltinDefault, StringComparison.Ordinal) ||
            path.StartsWith(BuiltinExtra, StringComparison.Ordinal);
    }
}
