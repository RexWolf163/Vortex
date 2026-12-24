#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.BuffLogics.Abstractions
{
    public abstract partial class BuffModifierLogic
    {
        /// <summary>
        /// Самопроверка семейства: у каждого поля-перечисления наследника значение из списка. Остальные параметры
        /// наследника — в <see cref="SelfCheckModifier"/>
        /// </summary>
        /// <remarks>Перечисления-флаги не поддерживаются: их сочетание проверка сочтёт неизвестным.</remarks>
        /// <param name="issues">Замечания — дописываются в конец</param>
        protected sealed override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic |
                                       BindingFlags.DeclaredOnly;
            for (var type = GetType(); type != typeof(BuffModifierLogic); type = type.BaseType)
                foreach (var field in type.GetFields(flags))
                    if (field.FieldType.IsEnum && !Enum.IsDefined(field.FieldType, field.GetValue(this)))
                        issues.Add(new SelfCheckIssue(field.Name, SelfCheckIssueKind.Error,
                            $"Значение «{field.GetValue(this)}» неизвестно — в бою будет исключение."));

            SelfCheckModifier(issues);
        }

        /// <summary>Самопроверка параметров конкретной логики действия; по умолчанию — ничего</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        private protected virtual void SelfCheckModifier(List<SelfCheckIssue> issues)
        {
        }
    }
}
#endif
