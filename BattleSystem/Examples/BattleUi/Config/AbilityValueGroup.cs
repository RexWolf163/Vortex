using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.Unity.EditorTools.Attributes;
#if UNITY_EDITOR
using Vortex.BattleSystem.Examples.BattleUi.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
#endif

namespace Vortex.BattleSystem.Examples.BattleUi.Config
{
    /// <summary>
    /// Группа чисел способности: какие числа в неё входят и как они выводятся — блоком «иконка — текст» и в описании по
    /// ключу группы
    /// </summary>
    [Serializable, ClassLabel("$key")]
    public class AbilityValueGroup
    {
        /// <summary>
        /// Число, которое входит в группу: логика способности или баффа и эффект баффа. У логики одно число
        /// </summary>
        [Serializable]
        public struct Link
        {
            /// <summary>Имя типа логики</summary>
            [SerializeField, HorizontalGroup, HideLabel, ValueSelector("GetLogics")]
            private string logic;

            /// <summary>Эффект баффа; число не от баффа — <see cref="BuffEffect.None"/></summary>
            [SerializeField, HorizontalGroup, HideLabel]
            private BuffEffect effect;

            public string Logic => logic;

            public BuffEffect Effect => effect;

            /// <summary>Число — то самое</summary>
            /// <param name="value">Число способности</param>
            public bool IsFor(AbilityValue value) => logic == value.Logic.Name && effect == value.Effect;

            public override string ToString() => effect == BuffEffect.None ? logic : $"{logic} / {effect}";

#if UNITY_EDITOR
            /// <summary>
            /// Имена логик способностей и баффов, у которых бывает число. <see cref="ApplyBuff"/> своего не даёт — только
            /// числа логик баффа
            /// </summary>
            internal static List<string> GetLogics() => UnityEditor.TypeCache.GetTypesDerivedFrom<IAbilityValueSource>()
                .Concat(UnityEditor.TypeCache.GetTypesDerivedFrom<IBuffValueSource>())
                .Where(type => !type.IsAbstract && type != typeof(ApplyBuff)).Select(type => type.Name)
                .OrderBy(name => name).ToList();
#endif
        }

        [SerializeField, Tooltip("Ключ группы: в описании способности {ключ} заменяется её числами")]
        private string key;

        [SerializeField, PreviewField, Tooltip("Иконка блока; пусто — блока нет, группа только для описания")]
        private Sprite icon;

        [SerializeField, Tooltip("Вид одного числа в блоке; {0} — число")]
        private string template = "{0}";

        [SerializeField, InfoBox("$GetExample")]
        private bool collapse;

        [SerializeField, ListDrawerSettings(ShowFoldout = false)]
        private Link[] links = new Link[0];

        [SerializeField, ValueSelector("GetConditions", Placeholder = "— нет —"), InfoBox("$GetConditionInfo")]
        [Tooltip("Условие (например, шанс), число которого блок показывает вместо чисел группы")]
        private string condition = string.Empty;

        [SerializeField, HideIf("@string.IsNullOrEmpty(condition)"), Tooltip("Вид числа условия в блоке; {0} — число")]
        private string conditionTemplate = "{0}%";

        /// <summary>Ключ: в описании способности <c>{ключ}</c> заменяется числами группы</summary>
        public string Key => key;

        /// <summary>Иконка блока; <c>null</c> — блока нет, группа только для описания</summary>
        public Sprite Icon => icon;

        /// <summary>Вид одного числа в блоке для <see cref="string.Format(string, object)"/>; в описании — голое число</summary>
        public string Template => template;

        /// <summary>Равные числа подряд пишутся один раз с множителем: «2x12» вместо «12+12»</summary>
        public bool IsCollapsed => collapse;

        /// <summary>Какие числа входят в группу</summary>
        public IReadOnlyList<Link> Links => links;

        /// <summary>
        /// Имя типа условия, число которого блок показывает вместо чисел группы, если оно стоит над баффом с эффектом
        /// группы. Пусто — блок всегда показывает числа группы. На описание не влияет
        /// </summary>
        public string Condition => condition;

        /// <summary>Вид числа условия в блоке; <c>{0}</c> — число</summary>
        public string ConditionTemplate => conditionTemplate;

        /// <summary>
        /// Число условия, которое блок показывает вместо чисел группы: условие то самое, а бафф под ним даёт эффект
        /// одного из чисел группы
        /// </summary>
        /// <param name="value">Число способности</param>
        public bool IsCondition(AbilityValue value) =>
            !string.IsNullOrEmpty(condition) && condition == value.Logic.Name &&
            value.GovernedEffect != BuffEffect.None && links.Any(link => link.Effect == value.GovernedEffect);

#if UNITY_EDITOR
        /// <summary>Имена условий по подписи в списке; пустое — без условия</summary>
        internal static Dictionary<string, string> GetConditions()
        {
            var names = new Dictionary<string, string> { { "— нет —", string.Empty } };
            foreach (var type in UnityEditor.TypeCache.GetTypesDerivedFrom<LogicCondition>())
                if (!type.IsAbstract)
                    names.Add(type.Name, type.Name);
            return names;
        }

        private string GetConditionInfo() => string.IsNullOrEmpty(condition)
            ? "Блок показывает числа группы."
            : $"Бафф с эффектом группы накладывается с условием «{condition}» — блок показывает число условия: " +
              $"«{AbilityTextController.Join(new long[] { 2500 }, conditionTemplate, false)}». Условия нет — числа " +
              "группы. В описании — всегда числа группы.";

        private string GetExample() =>
            (collapse ? "Равные числа подряд сворачиваются: 12, 12 и 5 — " : "Числа пишутся все: 12, 12 и 5 — ")
            + $"«{AbilityTextController.Join(new long[] { 1200, 1200, 500 }, template, collapse)}».";
#endif
    }
}
