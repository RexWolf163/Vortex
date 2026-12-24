#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.Battlefields.Settings
{
    /// <summary>
    /// Самопроверка настроек полей для Data Tests: один ассет в папках <c>Resources</c>, ключи и ссылки на префабы.
    /// Данные не меняет.
    /// </summary>
    /// <remarks>
    /// Здесь проверяется, что способ загрузки выбран; указан ли в нём сам префаб, проверяет самопроверка ссылки.
    /// </remarks>
    public sealed partial class BattleSystemBattlefieldsSettings : ISelfCheck
    {
        /// <summary>Самопроверка настроек полей боя</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            issues.AddResourcesDuplicates(this);

            var keys = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < battlefields.Length; i++)
            {
                var field = $"{nameof(battlefields)}[{i}]";
                var key = battlefields[i].Key;
                if (string.IsNullOrEmpty(key))
                    issues.Add(Error(field, "Ключ поля не задан: выбрать поле нельзя."));
                else if (!keys.Add(key))
                    issues.Add(Error(field, $"Ключ «{key}» повторяется: выбирается только первое поле с ним."));

                if (battlefields[i].Prefab == null)
                    issues.Add(Error($"{field}.prefab",
                        $"Поле «{key}»: ссылка на префаб не задана или её тип не найден."));
                else
                    issues.AddNested($"{field}.prefab", battlefields[i].Prefab);
            }

            return issues;
        }

        private static SelfCheckIssue Error(string field, string message) =>
            new(field, SelfCheckIssueKind.Error, message);
    }
}
#endif
