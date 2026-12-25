using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.CombatMath.Bus;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Состояние цели, от которого зависят вклады и добивание: признаки, защита, доля здоровья. Только чтение.
    /// </summary>
    internal static class TargetStateController
    {
        /// <summary>Наименьший порог здоровья, целые проценты максимума: при 0 условие не выполнится никогда</summary>
        internal const int MinThresholdPercent = 1;

        /// <summary>Наибольший порог здоровья, целые проценты максимума: действует на любую раненую цель</summary>
        internal const int MaxThresholdPercent = 100;

        /// <summary>Буфер одной проверки признака; вне вызова пуст</summary>
        private static readonly List<Modifier> Buffer = new();

        /// <summary>
        /// Цель защищена от удара: признак «щит», положительное сопротивление урону любого типа или типу удара
        /// </summary>
        /// <param name="target">Цель</param>
        /// <param name="damageType">Тип урона удара</param>
        internal static bool IsProtected(ExamplePawn target, DamageType damageType) =>
            HasSign(target, ExampleModifierKeys.Shield) ||
            CombatMathBus.GetResistance(target, new DamageType()) > 0 ||
            CombatMathBus.GetResistance(target, damageType) > 0;

        /// <summary>У пешки есть модификатор-признак</summary>
        /// <param name="pawn">Пешка</param>
        /// <param name="key">Ключ признака</param>
        /// <exception cref="InvalidOperationException">Сбор отказал</exception>
        internal static bool HasSign(ExamplePawn pawn, string key)
        {
            try
            {
                CollectSign(pawn, key, Buffer);
                return Buffer.Count > 0;
            }
            finally
            {
                Buffer.Clear();
            }
        }

        /// <summary>Собрать модификаторы-признаки пешки: по ним видно, кто признак дал</summary>
        /// <param name="pawn">Пешка</param>
        /// <param name="key">Ключ признака</param>
        /// <param name="signs">Признаки — дописываются в конец</param>
        /// <exception cref="InvalidOperationException">
        /// Сбор отказал: ответить «признака нет» значило бы скрыть нарушение источника
        /// </exception>
        internal static void CollectSign(ExamplePawn pawn, string key, List<Modifier> signs)
        {
            if (!pawn.CollectModifiers(key, signs))
                throw new InvalidOperationException(
                    $"Пешка {pawn.Id}: сбор модификаторов «{key}» отказал — причина в логе.");
        }

        /// <summary>Доля здоровья от максимума строго ниже порога — по значениям в текущем кадре</summary>
        /// <param name="pawn">Пешка</param>
        /// <param name="thresholdPercent">
        /// Порог, целые проценты: от <see cref="MinThresholdPercent"/> до <see cref="MaxThresholdPercent"/> — границы
        /// сверяет состав способности
        /// </param>
        private static bool IsHealthBelow(ExamplePawn pawn, int thresholdPercent) =>
            checked(pawn.GetParameter(ExampleParameterKeys.Hp).ValueInFrame() * 100) <
            checked(pawn.GetParameter(ExampleParameterKeys.HpMax).ValueInFrame() * thresholdPercent);

        /// <summary>Здоровье пешки подходит под условия логики; порога в них нет — подходит любое</summary>
        /// <param name="pawn">Пешка</param>
        /// <param name="conditions">Условия логики</param>
        internal static bool IsHealthAllowed(ExamplePawn pawn, LogicConditions conditions) =>
            conditions.HealthThresholdPercent is not { } threshold || IsHealthBelow(pawn, threshold);
    }
}
