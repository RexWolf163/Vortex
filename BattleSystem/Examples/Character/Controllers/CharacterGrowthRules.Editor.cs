#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.Character.Controllers
{
    /// <summary>
    /// Чем негоден рост характеристики в пресете: K меньше наименьшего значения этой характеристики или неверный бонус.
    /// </summary>
    /// <remarks>
    /// Граница K та же, что у ответа формулы, и берётся у расчёта: наименьшее значение характеристики одно на всех
    /// уровнях, а K — её основа.
    /// </remarks>
    internal static class CharacterGrowthRules
    {
        /// <summary>
        /// Первый бонус, который уже не приводится к <c>decimal</c>, — в нём считают формулы роста
        /// </summary>
        private const float BonusLimit = (float)decimal.MaxValue;

        /// <summary>Дописать замечания о росте</summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        /// <param name="field">Путь роста в пресете</param>
        /// <param name="title">Имя характеристики для сообщения</param>
        /// <param name="key">Ключ характеристики</param>
        /// <param name="growth">Рост</param>
        internal static void Check(List<SelfCheckIssue> issues, string field, string title, string key,
            CharacterGrowth growth)
        {
            var minimum = CharacterGrowthController.GetMinimum(key);
            if (growth.K < minimum)
                issues.Add(new SelfCheckIssue($"{field}.k", SelfCheckIssueKind.Error,
                    $"{title}: K — {growth.K}, нужно не меньше {minimum}."));

            // Условие ложно и для «не числа», и для бесконечности
            if (!(growth.LevelBonus >= 0f && growth.LevelBonus < BonusLimit))
                issues.Add(new SelfCheckIssue($"{field}.levelBonus", SelfCheckIssueKind.Error,
                    $"{title}: бонус за уровень — {growth.LevelBonus}, нужно число от 0, которое вмещает decimal."));
        }
    }
}
#endif
