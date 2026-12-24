#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.Character
{
    /// <summary>
    /// Форма класса, который хранит слот пакета (формула роста, расширение пресета): свой <c>[Serializable]</c> и
    /// конструктор без параметров. Без них данные не сохраняются, а инспектор не создаёт элемент.
    /// </summary>
    internal static class CharacterTypeForm
    {
        /// <summary>Дописать замечания о форме класса</summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        /// <param name="field">Путь слота; пусто — объект целиком</param>
        /// <param name="type">Точный тип элемента</param>
        internal static void Check(List<SelfCheckIssue> issues, string field, Type type)
        {
            if (!type.IsDefined(typeof(SerializableAttribute), false))
                issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error,
                    $"Класс {type.Name} без собственного [Serializable]."));
            if (type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null,
                    Type.EmptyTypes, null) == null)
                issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error,
                    $"У класса {type.Name} нет конструктора без параметров."));
        }
    }
}
#endif
