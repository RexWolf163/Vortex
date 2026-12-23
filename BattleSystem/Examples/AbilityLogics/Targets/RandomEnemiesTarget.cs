using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Targets
{
    /// <summary>
    /// Вид цели «случайные враги»: заданное число разных живых противников, кроме выбранного игроком. Подходящих не больше
    /// заданного числа — берутся все, без броска.
    /// </summary>
    /// <remarks>Имя поля заморожено: на нём держатся данные пресетов.</remarks>
    [Serializable, Preserve]
    public sealed partial class RandomEnemiesTarget : RandomTargetKind, IValueRequirement
    {
        [SerializeField, Min(1), Tooltip("Сколько разных врагов заденет способность; не меньше 1.")]
        private int count = 1;

        /// <summary>Сколько целей нужно, не меньше 1</summary>
        public int Count => count;

        /// <summary>Описание вида с текущим числом целей</summary>
        public override string Description => $"Случайные живые враги, до {count}, кроме выбранного; не повторяются.";

        /// <summary>Враги, кроме выбранного</summary>
        public override TargetZones Zones => TargetZones.OtherEnemies;

        /// <summary>Только живые</summary>
        public override bool AllowsDead => false;

        /// <summary>Все живые противники: пока выбор не сделан, случай может указать на любого</summary>
        /// <param name="query">Герой и стороны боя</param>
        protected internal override IReadOnlyList<ExamplePawn> GetAllowed(in TargetQuery query) =>
            TargetsController.GetLiving(query.Enemies);

        /// <summary>Живые противники, кроме выбранного</summary>
        /// <param name="query">Герой и стороны боя</param>
        /// <param name="selected">Выбор игрока — эти пешки не берутся</param>
        protected internal override IReadOnlyList<ExamplePawn> Resolve(in TargetQuery query,
            IReadOnlyList<ExamplePawn> selected)
        {
            var candidates = TargetsController.GetLiving(query.Enemies);
            candidates.RemoveAll(pawn => TargetsController.Contains(selected, pawn));
            return candidates;
        }

        /// <summary>Заданное число разных; порядок — порядок выбора</summary>
        /// <param name="candidates">Подходящие противники</param>
        /// <param name="pick">Случайный номер; вызывается, только если подходящих больше, чем нужно</param>
        protected internal override IReadOnlyList<ExamplePawn> Pick(IReadOnlyList<ExamplePawn> candidates,
            Func<int, int> pick) => RandomPickController.PickDistinct(candidates, count, pick);

        /// <summary>Число целей не меньше 1</summary>
        void IValueRequirement.CheckValues(List<ValueProblem> problems) =>
            LogicRequirementController.CheckRange(problems, nameof(count), "Число случайных целей", count, 1);
    }
}
