using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Логика, которая бьёт цели своего вида. Наследник называет параметры урона удара и долю, с которой их применяют;
    /// сам урон он не считает.
    /// </summary>
    /// <remarks>
    /// Урон удара — параметры × (доля + вклады), с критом или без; считает его математика боя, одинаково в бою и в пробе.
    /// Вклады называют логики <see cref="HitContributionLogic"/> той же способности: удар спрашивает их сам, порядок
    /// слотов не важен. Черты других носителей меняют удар модификаторами математики боя, а не записью в журнал.
    /// Способности с ударом нужен план <see cref="Logics.AbilityLaunchPlan"/>: только он ставит кадр удара с данными шага
    /// и знает число ударов. Свой вид удара можно добавить из другого пакета: там члены переопределяют как <c>protected override</c>.
    /// Негодные значения такого удара, в том числе долю меньше 0, состав способности не проверяет: их ищет самопроверка
    /// наследника, а в бою удар отказывает исключением, возможно уже после оплаты. Обычную атаку пешки он не задаёт: её
    /// параметры берут только у <see cref="Logics.BasicAttackHit"/> первой способности, см.
    /// <see cref="Controllers.PawnBasicAttack"/>. Остальные требования к наследнику — как у <see cref="SlotLogic"/>.
    /// </remarks>
    [Serializable]
    public abstract partial class AbilityHit : SlotLogic, IAnsweredKindsRequirement
    {
        /// <summary>Предрасчёт и удар</summary>
        IReadOnlyList<string> IAnsweredKindsRequirement.RequiredKinds =>
            new[] { ExampleCallKinds.AbilityForecast, ExampleCallKinds.Hit };

        /// <summary>Конструктор наследника</summary>
        protected AbilityHit()
        {
        }

        /// <summary>
        /// Параметры урона удара; от цели не зависят. Спрашивают в ударе и в запросе предрасчёта: только чтение — без
        /// броска и записи
        /// </summary>
        /// <param name="attacker">Пешка-владелец способности</param>
        /// <exception cref="ArgumentException">
        /// Значения параметров недопустимы — отказывает сам <see cref="HitMeasure"/>
        /// </exception>
        protected internal abstract HitMeasure GetMeasure(ExamplePawn attacker);

        /// <summary>Доля урона без вкладов, целые проценты: весь урон = 100; не меньше 0</summary>
        protected internal abstract int SharePercent { get; }

        /// <summary>Чем негодна доля урона без вкладов; null — годна</summary>
        /// <param name="sharePercent">Доля, целые проценты</param>
        internal static string GetShareProblem(int sharePercent) =>
            sharePercent >= 0 ? null : $"Доля урона, %: {sharePercent}, а нужно не меньше 0.";
    }
}
