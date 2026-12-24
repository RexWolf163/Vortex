#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.Battle.Settings
{
    /// <summary>
    /// Самопроверка ассета настроек боя: поля в пределах; слот расширений, списки расширений пешки и боя без пустых
    /// элементов и повторов точного типа — по тем же правилам, что и загрузка; плюс замечания самих расширений, если
    /// они себя проверяют, и замечания частей подсистем.
    /// </summary>
    /// <remarks>
    /// Замечания по полям, пустым элементам и повторам означают, что бой откажет в старте. Замечания расширений — их
    /// собственные: вид задаёт расширение, на старт боя они не влияют. Смысл замечаний частей подсистем задаёт сама
    /// часть.
    /// </remarks>
    public sealed partial class BattleSystemBattleSettings : ISelfCheck
    {
        /// <summary>Самопроверка ассета</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            issues.AddResourcesDuplicates(this);
            if (!IsValidMaxPawnsPerSide(maxPawnsPerSide))
                issues.Add(Error(nameof(maxPawnsPerSide),
                    "Максимум пешек на стороне меньше 1 — бой откажет в старте."));
            if (!IsValidHpShare(hpShare))
                issues.Add(Error(nameof(hpShare),
                    "Доля HP должна быть больше 0 и не больше 1 — бой откажет в старте."));
            if (!IsValidManaShare(manaShare))
                issues.Add(Error(nameof(manaShare), "Доля маны должна быть от 0 до 1 — бой откажет в старте."));
            if (!IsValidWatchdogSeconds(watchdogSeconds))
                issues.Add(Error(nameof(watchdogSeconds),
                    "Время сторожа должно быть больше 0 и конечным — бой откажет в старте."));
            if (!HasRollLogic)
                issues.Add(Error(nameof(rollLogic),
                    "Логика броска не выбрана или её тип не найден (класс перенесён без [MovedFrom] или выключена " +
                    "сборка) — бой откажет в старте."));

            CheckTypes(issues, nameof(extensions), extensions);
            CheckTypes(issues, nameof(pawnExtensions), pawnExtensions);
            CheckTypes(issues, nameof(battleExtensions), battleExtensions);
            SelfCheckParts(issues);
            return issues;
        }

        /// <summary>
        /// Замечания по списку моделей: пустой элемент, повтор типа, затем собственные замечания элемента, если он себя
        /// проверяет
        /// </summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        /// <param name="field">Имя поля списка</param>
        /// <param name="items">Список из поля <c>[SerializeReference]</c></param>
        private static void CheckTypes<T>(List<SelfCheckIssue> issues, string field, IReadOnlyList<T> items)
            where T : class
        {
            for (var i = 0; i < items.Count; i++)
            {
                var path = $"{field}[{i}]";
                if (items[i] == null)
                    issues.Add(Error(path,
                        "Пустой элемент или тип расширения не найден (класс перенесён без [MovedFrom] или выключена " +
                        "сборка) — бой откажет в старте."));
                else if (IsRepeatedType(items, i))
                    issues.Add(Error(path,
                        $"Повтор типа расширения {items[i].GetType().Name} — бой откажет в старте."));
                else
                    issues.AddNested(path, items[i]);
            }
        }

        /// <summary>
        /// Точка подключения частей подсистем к самопроверке: часть дописывает свои замечания. Реализует ровно одна
        /// часть (состав частей фиксирован); второй части — своя точка запросом на изменение. Без части вызов убирает
        /// компилятор
        /// </summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        partial void SelfCheckParts(List<SelfCheckIssue> issues);

        private static SelfCheckIssue Error(string field, string message) =>
            new(field, SelfCheckIssueKind.Error, message);
    }
}
#endif
