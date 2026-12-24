#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Vortex.Unity.DataTestsSystem.SelfCheck
{
    /// <summary>
    /// Проверка единственности ассета в папках <c>Resources</c> — для ассетов настроек, которые редактор создаёт сам,
    /// а код берёт первым найденным.
    /// </summary>
    /// <remarks>
    /// Второй ассет того же типа появляется, когда автосоздание не увидело существующий: он ещё не импортирован
    /// (первый запуск с пустой <c>Library</c>) или перенесён в другую папку. В сборку попадают оба, и какой из них
    /// загрузится — не определено.
    /// </remarks>
    public static class SelfCheckResourcesDuplicates
    {
        private const string ResourcesFolder = "Resources";

        /// <summary>
        /// Самопроверка ассета, у которого других правил нет: только единственность в папках <c>Resources</c>.
        /// </summary>
        /// <param name="asset">Проверяемый ассет.</param>
        public static List<SelfCheckIssue> Check(ScriptableObject asset)
        {
            var issues = new List<SelfCheckIssue>();
            issues.AddResourcesDuplicates(asset);
            return issues;
        }

        /// <summary>
        /// Добавить ошибку, если <paramref name="asset"/> лежит в папке <c>Resources</c> и в папках <c>Resources</c>
        /// есть другие ассеты точно такого же типа. Ассет вне <c>Resources</c> (вариант для подмены файла и т. п.)
        /// не проверяется и дублем не считается.
        /// </summary>
        /// <param name="issues">Замечания ассета.</param>
        /// <param name="asset">Проверяемый ассет.</param>
        public static void AddResourcesDuplicates(this List<SelfCheckIssue> issues, ScriptableObject asset)
        {
            var type = asset.GetType();
            var others = FindOthersInResources(AssetDatabase.GetAssetPath(asset), type);
            if (others.Count == 0)
                return;

            issues.Add(new SelfCheckIssue(null, SelfCheckIssueKind.Error,
                $"В папках Resources есть другие ассеты типа {type.Name}: {string.Join(", ", others)}. " +
                "Ассет должен быть один: в сборку попадут все, и какой загрузится — не определено."));
        }

        /// <summary>
        /// Пути других ассетов точно такого же типа в папках <c>Resources</c>, по алфавиту. Пусто — других нет либо
        /// сам ассет лежит вне <c>Resources</c>.
        /// </summary>
        /// <param name="assetPath">Путь проверяемого ассета от корня проекта.</param>
        /// <param name="type">Тип главного объекта ассета; наследники и одноимённые типы не считаются.</param>
        public static List<string> FindOthersInResources(string assetPath, Type type)
        {
            var others = new List<string>();
            if (!IsInResources(assetPath))
                return others;

            foreach (var guid in AssetDatabase.FindAssets($"t:{type.Name}"))
            {
                var otherPath = AssetDatabase.GUIDToAssetPath(guid);
                if (otherPath != assetPath && IsInResources(otherPath) &&
                    AssetDatabase.GetMainAssetTypeAtPath(otherPath) == type)
                    others.Add(otherPath);
            }

            others.Sort(StringComparer.Ordinal);
            return others;
        }

        /// <summary>Путь лежит в папке <c>Resources</c> на любом уровне; имя файла не в счёт.</summary>
        public static bool IsInResources(string path)
        {
            var segments = path.Split('/');
            for (var i = 0; i < segments.Length - 1; i++)
                if (string.Equals(segments[i], ResourcesFolder, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }
    }
}
#endif
