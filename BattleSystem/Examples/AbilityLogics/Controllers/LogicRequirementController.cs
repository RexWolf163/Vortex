using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Logics;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Настройка одной логики против того, что она о себе объявила: виды обращения, вид кадра, приоритет, вид цели,
    /// значения. Эти же проверки вызывают состав способности в бою и самопроверка в редакторе. Логика, которая ничего не
    /// объявила, проходит.
    /// </summary>
    internal static class LogicRequirementController
    {
        /// <summary>Наименьший шанс логики, целые проценты: при 0 она не сработает никогда</summary>
        internal const int MinChancePercent = 1;

        /// <summary>Наибольший шанс логики, целые проценты: всегда, без броска</summary>
        internal const int MaxChancePercent = 100;

        /// <summary>Чем выбранные виды обращения отличаются от объявленных; пусто — ничем</summary>
        /// <param name="logic">Логика</param>
        internal static List<string> CheckAnsweredKinds(SlotLogic logic) =>
            logic is IAnsweredKindsRequirement requirement
                ? Compare("Вид обращения", logic.AnsweredKinds, requirement.RequiredKinds)
                : new List<string>();

        /// <summary>
        /// Чем выбранные виды кадра отличаются от объявленного; пусто — ничем. Реакция без видов кадра отвечает на
        /// любой, поэтому объявившей вид кадра пустой список не подходит
        /// </summary>
        /// <param name="logic">Логика</param>
        internal static List<string> CheckFrameKinds(SlotLogic logic) =>
            logic is TraitReaction reaction and IFrameRequirement requirement
                ? Compare("Вид кадра", reaction.FrameKinds, new[] { requirement.RequiredFrameKind })
                : new List<string>();

        /// <summary>Чем приоритет отличается от объявленного; null — ничем</summary>
        /// <param name="logic">Логика</param>
        internal static string CheckPriority(SlotLogic logic) =>
            logic is IFrameRequirement requirement && logic.Priority != requirement.RequiredPriority
                ? $"Приоритет {logic.Priority}, а порядок шагов способности держится на {requirement.RequiredPriority}."
                : null;

        /// <summary>Чем негоден вид цели логики; null — годен</summary>
        /// <param name="user">Логика с видом цели</param>
        internal static string CheckTargetKind(ITargetKindUser user) => user.TargetKind switch
        {
            null => "Вид цели не задан.",
            { Zones: TargetZones.None } kind => $"Вид цели {kind.GetType().Name} не называет, кого может задеть.",
            { Choice: TargetChoice.Random } kind and not RandomTargetKind =>
                $"Вид цели {kind.GetType().Name} объявил, что цели выбирает случай, но выбирать ему нечем: наследуйте " +
                $"его от {nameof(RandomTargetKind)}.",
            _ => null
        };

        /// <summary>Негодные значения настройки логики или вида цели; пусто — годны все</summary>
        /// <param name="requirement">Логика или вид цели; null — требований к значениям нет</param>
        internal static List<ValueProblem> CheckValues(IValueRequirement requirement)
        {
            var problems = new List<ValueProblem>();
            requirement?.CheckValues(problems);
            return problems;
        }

        /// <summary>Дописать готовое расхождение</summary>
        /// <param name="problems">Расхождения — дописываются в конец</param>
        /// <param name="field">Имя сериализуемого поля</param>
        /// <param name="text">Чем плохо значение; null — годно, ничего не дописывается</param>
        internal static void AddProblem(List<ValueProblem> problems, string field, string text)
        {
            if (text != null)
                problems.Add(new ValueProblem(field, text));
        }

        /// <summary>Целое число в диапазоне; иначе — дописать расхождение</summary>
        /// <param name="problems">Расхождения — дописываются в конец</param>
        /// <param name="field">Имя сериализуемого поля</param>
        /// <param name="title">Название величины с большой буквы</param>
        /// <param name="value">Значение</param>
        /// <param name="min">Наименьшее допустимое</param>
        /// <param name="max">Наибольшее допустимое</param>
        internal static void CheckRange(List<ValueProblem> problems, string field, string title, int value, int min,
            int max = int.MaxValue)
        {
            if (value >= min && value <= max)
                return;
            var limit = max == int.MaxValue ? $"не меньше {min}" : $"от {min} до {max}";
            problems.Add(new ValueProblem(field, $"{title}: {value}, а нужно {limit}."));
        }

        /// <summary>Шанс логики в диапазоне; иначе — дописать расхождение</summary>
        /// <param name="problems">Расхождения — дописываются в конец</param>
        /// <param name="field">Имя сериализуемого поля</param>
        /// <param name="title">Название шанса с большой буквы</param>
        /// <param name="chancePercent">Шанс, целые проценты</param>
        internal static void CheckChance(List<ValueProblem> problems, string field, string title, int chancePercent) =>
            CheckRange(problems, field, title, chancePercent, MinChancePercent, MaxChancePercent);

        private static List<string> Compare(string title, IEnumerable<string> actual, IReadOnlyList<string> required)
        {
            var differences = new List<string>();
            var extra = new HashSet<string>(actual, StringComparer.Ordinal);
            foreach (var kind in required)
                if (!extra.Remove(kind))
                    differences.Add($"{title} «{kind}» не выбран — логика на нём не сработает.");
            foreach (var kind in extra)
                differences.Add($"{title} «{kind}» логике не подходит.");
            return differences;
        }
    }
}
