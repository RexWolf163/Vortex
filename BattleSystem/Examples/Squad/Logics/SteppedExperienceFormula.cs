using System;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.Squad.Abstractions;
#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.BattleSystem.Examples.Squad.Logics
{
    /// <summary>
    /// Комплектная формула опыта: переход на следующий уровень стоит <c>основа + прирост × (уровень − 1)</c>, стоимости
    /// складываются.
    /// </summary>
    /// <remarks>
    /// Имена типа и полей заморожены данными ассета настроек: перенос и переименование — только с <c>[MovedFrom]</c> и
    /// <c>[FormerlySerializedAs]</c>.
    /// </remarks>
    [Serializable, Preserve]
    internal sealed class SteppedExperienceFormula : ExperienceFormula
    {
        [SerializeField, Min(1), Tooltip("Постоянная часть стоимости каждого перехода.")]
        private int basis = 100;

        [SerializeField, Min(0), Tooltip("На сколько каждый следующий переход дороже предыдущего.")]
        private int step = 50;

        /// <summary>Описание правила для инспектора настроек</summary>
        public override string Description =>
            $"Переход на уровень 2 стоит {(long)basis + step} опыта, каждый следующий дороже на {step}.";

        /// <summary>Сколько всего опыта нужно, чтобы получить уровень</summary>
        /// <param name="level">Уровень, не меньше 2</param>
        /// <returns>Сумма стоимостей всех переходов до этого уровня</returns>
        /// <exception cref="OverflowException">Ответ больше <c>long</c></exception>
        public override long GetTotal(int level)
        {
            checked
            {
                var transitions = level - 1L;
                return transitions * basis + transitions * (transitions + 1) / 2 * step;
            }
        }

#if UNITY_EDITOR
        /// <summary>Самопроверка параметров: при таких значениях нужный опыт растёт с каждым уровнем</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            if (basis < 1)
                issues.Add(new SelfCheckIssue(nameof(basis), SelfCheckIssueKind.Error, $"Основа {basis} меньше 1."));
            if (step < 0)
                issues.Add(new SelfCheckIssue(nameof(step), SelfCheckIssueKind.Error, $"Прирост {step} меньше 0."));
        }
#endif
    }
}
