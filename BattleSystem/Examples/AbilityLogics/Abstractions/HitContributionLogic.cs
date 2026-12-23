using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Логика, которая называет одну величину вклада в удар способности по одной цели: добавку к доле урона или к шансу
    /// крита.
    /// </summary>
    /// <remarks>
    /// Спрашивает её сам удар, поэтому место вклада в слотах не важно, а виды обращения не выбирают. К каким ударам он
    /// относится, решает заявка <see cref="ITargetKindUser"/>: есть — к удару того же вида, нет — ко всем ударам
    /// способности. Удара, к которому относится вклад, нет — способность собрана неверно. Свой вклад можно добавить из
    /// другого пакета; там члены переопределяют как <c>protected override</c>. Негодные значения такого вклада состав
    /// способности не проверяет — только его самопроверка. Остальные требования к наследнику — как у
    /// <see cref="SlotLogic"/>.
    /// </remarks>
    [Serializable]
    public abstract partial class HitContributionLogic : SlotLogic, IAnsweredKindsRequirement
    {
        /// <summary>
        /// Метки, под которыми удар складывает вклады. Новая метка здесь — только проверка: складывать её удар начнёт,
        /// когда назовёт сам
        /// </summary>
        internal static readonly IReadOnlyList<string> ContributionTags =
            new[] { ExampleJournalTags.HitPower, ExampleJournalTags.HitCritShift };

        /// <summary>Ни одного: вклад спрашивает сам удар</summary>
        IReadOnlyList<string> IAnsweredKindsRequirement.RequiredKinds => new string[0];

        /// <summary>Конструктор наследника</summary>
        protected HitContributionLogic()
        {
        }

        /// <summary>Источник — пешка образца</summary>
        public sealed override Type SourceType => typeof(ExamplePawn);

        /// <summary>Цель — пешка образца</summary>
        public sealed override Type TargetType => typeof(ExamplePawn);

        /// <summary>
        /// Метка, под которой складывают вклад: <see cref="ExampleJournalTags.HitPower"/> — величина в процентах,
        /// <see cref="ExampleJournalTags.HitCritShift"/> — в процентных пунктах. Других меток удар не складывает
        /// </summary>
        protected internal abstract string Tag { get; }

        /// <summary>
        /// Величина вклада в удар по цели. Спрашивают в ударе — в бою и в пробе, до проверки уклонения, — а вклад в шанс
        /// крита ещё и в запросе предрасчёта: только чтение — без броска и записи
        /// </summary>
        /// <param name="attacker">Пешка-владелец способности</param>
        /// <param name="target">Цель удара</param>
        /// <param name="damageType">Тип урона удара, к которому относится вклад; всегда определён</param>
        /// <returns>Целое; минус ослабляет, 0 — вклада нет</returns>
        protected internal abstract int GetValue(ExamplePawn attacker, ExamplePawn target, DamageType damageType);

        /// <summary>Удар складывает вклады с этой меткой</summary>
        /// <param name="tag">Метка</param>
        internal static bool IsContributionTag(string tag)
        {
            foreach (var known in ContributionTags)
                if (known == tag)
                    return true;
            return false;
        }
    }
}
