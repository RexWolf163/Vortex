#if UNITY_EDITOR
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>Редакторная часть удара обычной атаки: список ключей силы и самопроверка. Данные не меняет.</summary>
    public sealed partial class BasicAttackHit
    {
        /// <summary>Тип урона есть в настройках «Математика боя»</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckHit(List<SelfCheckIssue> issues)
        {
            if (damageType != null)
                issues.AddNested(nameof(damageType), damageType);
        }

        /// <summary>Пункты списка поля <c>powerKey</c>; имя метода задано строкой в атрибуте поля</summary>
        private static IEnumerable<ValueDropdownItem<string>> PowerKeyOptions()
        {
            foreach (var option in PowerKeys)
                yield return new ValueDropdownItem<string>(option.Title, option.Key);
        }
    }
}
#endif
