using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Удар обычной атаки: бьёт в полную силу своими параметрами урона. У первой способности пешки эти параметры — её
    /// обычная атака, их читает <see cref="PawnBasicAttack"/>.
    /// </summary>
    /// <remarks>Имена полей заморожены: на них держатся данные пресетов.</remarks>
    [Serializable, Preserve]
    public sealed partial class BasicAttackHit : AbilityHit, IValueRequirement
    {
        [SerializeField, ValueDropdown("@PowerKeyOptions()"), Tooltip("Параметр силы, от которого считается урон.")]
        private string powerKey = ExampleParameterKeys.Attack;

        [SerializeField, Tooltip("Тип урона из настроек «Математика боя».")]
        private DamageType damageType = new();

        [SerializeField, Min(0), Tooltip("Множитель силы, целые проценты: 100 = ×1.")]
        private int multiplierPercent = 100;

        /// <summary>Описание удара с текущими параметрами</summary>
        public override string Description => $"Удар: {multiplierPercent} % от «{powerKey}».";

        /// <summary>Допустимые ключи силы с названиями: их же предлагает список поля <c>powerKey</c></summary>
        private static readonly (string Title, string Key)[] PowerKeys =
        {
            ("Атака", ExampleParameterKeys.Attack),
            ("Сила способностей", ExampleParameterKeys.Ability)
        };

        /// <summary>
        /// Ключ силы — из допустимых; тип урона определён и множитель не меньше 0 — правила <see cref="HitMeasure"/>
        /// </summary>
        void IValueRequirement.CheckValues(List<ValueProblem> problems)
        {
            LogicRequirementController.AddProblem(problems, nameof(powerKey), GetPowerKeyProblem(powerKey));
            LogicRequirementController.AddProblem(problems, nameof(damageType),
                HitMeasure.GetDamageTypeProblem(damageType));
            LogicRequirementController.AddProblem(problems, nameof(multiplierPercent),
                HitMeasure.GetMultiplierProblem(multiplierPercent));
        }

        /// <summary>Параметры урона из полей; незаполненные — исключение</summary>
        internal HitMeasure Measure => new(powerKey, damageType, multiplierPercent);

        /// <summary>Параметры урона из полей</summary>
        /// <param name="attacker">Не читается</param>
        protected internal override HitMeasure GetMeasure(ExamplePawn attacker) => Measure;

        /// <summary>Удар в полную силу</summary>
        protected internal override int SharePercent => 100;

        /// <summary>Чем негоден ключ силы; null — годен</summary>
        private static string GetPowerKeyProblem(string key)
        {
            var titles = new List<string>();
            foreach (var option in PowerKeys)
            {
                if (option.Key == key)
                    return null;
                titles.Add(option.Title);
            }

            return $"Ключ силы «{key}» — не из допустимых: {string.Join(", ", titles)}.";
        }
    }
}
