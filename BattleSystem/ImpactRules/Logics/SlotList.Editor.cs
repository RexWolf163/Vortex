#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.ImpactRules.Logics
{
    /// <summary>
    /// Редакторная часть слот-списка: самопроверка — пустые слоты, один экземпляр логики в двух слотах (дублирование
    /// элемента <c>[SerializeReference]</c> копирует ссылку), замечания каждой логики; сверка понимаемых типов с типами
    /// пешек владельца. Данные не меняет.
    /// </summary>
    public sealed partial class SlotList : ISelfCheck
    {
        /// <summary>Самопроверка слот-списка</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
            for (var i = 0; i < slots.Count; i++)
            {
                var path = $"{nameof(slots)}[{i}]";
                var logic = slots[i];
                if (logic == null)
                {
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error, "Пустой слот."));
                    continue;
                }

                if (!seen.Add(logic))
                {
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                        "Тот же экземпляр логики стоит в другом слоте (дублирование ссылки) — создайте логику заново."));
                    continue;
                }

                issues.AddNested(path, logic);
            }

            return issues;
        }

        /// <summary>Путь слота от владельца списка — для замечаний, которые владелец пишет о своих слотах сам</summary>
        /// <param name="fieldPath">Путь слот-списка у владельца</param>
        /// <param name="index">Номер слота, с 0</param>
        public static string GetSlotPath(string fieldPath, int index) => $"{fieldPath}.{nameof(slots)}[{index}]";

        /// <summary>
        /// Сверка понимаемых типов логик с типами пешек владельца: тип пешки владельца должен приводиться к
        /// понимаемому типу логики. Вызывает пресет-владелец, знающий свои типы.
        /// </summary>
        /// <param name="issues">Замечания владельца — дописываются в конец</param>
        /// <param name="fieldPath">Путь слот-списка у владельца</param>
        /// <param name="sourceType">Тип пешки-источника у владельца; null — не сверять</param>
        /// <param name="targetType">Тип пешек-целей у владельца; null — не сверять</param>
        public void CheckInputTypes(List<SelfCheckIssue> issues, string fieldPath, Type sourceType, Type targetType)
        {
            for (var i = 0; i < slots.Count; i++)
            {
                var logic = slots[i];
                if (logic == null)
                    continue;
                var path = GetSlotPath(fieldPath, i);
                if (sourceType != null && !logic.UnderstandsSource(sourceType))
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                        $"Логика понимает источник {logic.SourceType.Name}, у владельца — {sourceType.Name}."));
                if (targetType != null && !logic.UnderstandsTarget(targetType))
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                        $"Логика понимает цели {logic.TargetType.Name}, у владельца — {targetType.Name}."));
            }
        }
    }
}
#endif
