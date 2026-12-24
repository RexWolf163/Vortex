#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>Редакторная часть баффа характеристики: список характеристик и самопроверка. Данные не меняет.</summary>
    public sealed partial class CharacteristicBuff
    {
        /// <summary>Характеристика — из допустимых</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        private protected override void SelfCheckModifier(List<SelfCheckIssue> issues)
        {
            if (!Array.Exists(Characteristics, option => option.Key == characteristicKey))
                issues.Add(new SelfCheckIssue(nameof(characteristicKey), SelfCheckIssueKind.Error,
                    $"Характеристики «{characteristicKey}» нет в списке — бафф ничего не изменит."));
        }

        /// <summary>Пункты списка поля <c>characteristicKey</c>; имя метода задано строкой в атрибуте поля</summary>
        private static IEnumerable<ValueDropdownItem<string>> CharacteristicOptions()
        {
            foreach (var option in Characteristics)
                yield return new ValueDropdownItem<string>(option.Title, option.Key);
        }
    }
}
#endif
