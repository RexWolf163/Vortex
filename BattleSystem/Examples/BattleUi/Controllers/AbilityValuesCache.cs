using System;
using System.Collections.Generic;
using System.Linq;
using Vortex.BattleSystem.Examples.BattleUi.Models;
using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Traits.Model;
using BattleState = Vortex.BattleSystem.Examples.Battle.Model.Enums.BattleState;

namespace Vortex.BattleSystem.Examples.BattleUi.Controllers
{
    /// <summary>
    /// Числа способностей для показа. Берутся один раз на пересчёт предрасчётов пешки и держатся до следующего: пока идёт
    /// проба, параметры пешки — от неё, и посчитанные в этот момент числа были бы неверны
    /// </summary>
    public static class AbilityValuesCache
    {
        private static readonly Dictionary<TraitInstance, IReadOnlyList<AbilityValue>> Values = new();

        /// <summary>Числа способностей пешки обновлены</summary>
        public static event Action<ExamplePawn> OnUpdated;

        /// <summary>Числа способности; в этом бою их ещё не считали — пусто</summary>
        /// <param name="ability">Способность</param>
        public static IReadOnlyList<AbilityValue> Get(TraitInstance ability) =>
            Values.TryGetValue(ability, out var values) ? values : new AbilityValue[0];

        /// <summary>
        /// Тип способности — по первому её числу из таких: урон удара, лечение, защита от урона
        /// (<see cref="BuffEffect.DamageReceived"/>). Ни одного нет — <see cref="AbilityKind.Default"/>
        /// </summary>
        /// <param name="ability">Способность</param>
        public static AbilityKind GetKind(TraitInstance ability) =>
            Get(ability).Select(GetKind).FirstOrDefault(kind => kind != AbilityKind.Default);

        private static AbilityKind GetKind(AbilityValue value)
        {
            if (typeof(AbilityHit).IsAssignableFrom(value.Logic))
                return AbilityKind.Attack;
            if (value.Logic == typeof(HealTarget))
                return AbilityKind.Heal;
            return value.Effect == BuffEffect.DamageReceived ? AbilityKind.Resist : AbilityKind.Default;
        }

        private static void OnForecastsUpdated(ExamplePawn pawn)
        {
            foreach (var ability in AbilityLogicsBus.GetAbilities(pawn))
                Values[ability] = AbilityLogicsBus.GetValues(ability);
            OnUpdated?.Invoke(pawn);
        }

        private static void OnStateChanged(BattleState previous, BattleState next)
        {
            if (next is BattleState.Off or BattleState.Loading)
                Values.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart()
        {
            OnUpdated = null;
            Values.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AttachOnStart()
        {
            AbilityLogicsBus.OnForecastsUpdated += OnForecastsUpdated;
            BattleBus.OnStateChanged += OnStateChanged;
        }
    }
}
