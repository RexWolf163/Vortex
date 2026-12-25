#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Vortex.BattleSystem.Examples.Character.Settings;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AI.Logics
{
    /// <summary>Редакторная часть обычного ИИ: пункты списка классов и самопроверка настройки.</summary>
    public sealed partial class UsualAi
    {
        /// <summary>Пункты списков классов; имя метода задано строкой в атрибутах полей</summary>
        private static IEnumerable<string> ClassOptions() => BattleSystemCharacterSettings.GetClassOptions();

        /// <summary>Порог, порядок лечения, списки классов и баффов</summary>
        /// <remarks>Бафф ищется в базе, загруженной в память: только что созданного в ней может ещё не быть</remarks>
        protected override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            if (healthThreshold < MinThreshold || healthThreshold > MaxThreshold)
                issues.Add(new SelfCheckIssue(nameof(healthThreshold), SelfCheckIssueKind.Error,
                    $"Порог здоровья {healthThreshold} % — нужно от {MinThreshold} до {MaxThreshold}."));
            if (!Enum.IsDefined(typeof(FullHealOrder), fullHeal))
                issues.Add(new SelfCheckIssue(nameof(fullHeal), SelfCheckIssueKind.Error,
                    $"Порядка лечения {(int)fullHeal} не существует."));

            var classes = ClassOptions().ToList();
            AiTypeForm.CheckKeys(issues, nameof(attackOrder), attackOrder, classes.Contains, "Класс");
            AiTypeForm.CheckKeys(issues, nameof(healOrder), healOrder, classes.Contains, "Класс");
            AiTypeForm.CheckKeys(issues, nameof(repeatedBuffs), repeatedBuffs,
                id => Database.GetRecords<BuffDefinition>().Any(buff => buff.GuidPreset == id), "Бафф");
        }
    }
}
#endif
