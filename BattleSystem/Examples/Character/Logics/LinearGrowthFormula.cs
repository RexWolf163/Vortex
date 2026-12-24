using System;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.Character.Abstractions;

namespace Vortex.BattleSystem.Examples.Character.Logics
{
    /// <summary>
    /// Комплектная формула роста: <c>K + floor(бонус × (уровень − 1))</c>. На первом уровне характеристика равна K.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Дробный остаток не теряется между уровнями: вниз округляется вся прибавка, а не бонус каждого уровня.</item>
    /// <item>Бонус, который не приводится к <c>decimal</c> (не число, бесконечность, слишком велик), или ответ больше
    /// <c>long</c> — исключение: формула не подставляет значение.</item>
    /// <item>Имя типа заморожено — слот настроек хранит формулу по имени: перенос — только с <c>[MovedFrom]</c>.</item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve]
    internal sealed class LinearGrowthFormula : GrowthFormula
    {
        /// <summary>Описание правила для инспектора настроек</summary>
        public override string Description =>
            "Значение = K + бонус × (уровень − 1), прибавка округляется вниз. На первом уровне — ровно K.";

        /// <summary>Значение характеристики на уровне</summary>
        /// <param name="k">K — основа характеристики в целых единицах</param>
        /// <param name="bonus">Бонус за уровень; может быть дробным</param>
        /// <param name="level">Уровень персонажа, не меньше 1</param>
        /// <returns>Значение в целых единицах, не ×100</returns>
        /// <exception cref="OverflowException">Бонус не приводится к <c>decimal</c> или ответ больше <c>long</c></exception>
        public override long Calculate(int k, float bonus, int level) =>
            (long)Math.Floor(k + (decimal)bonus * (level - 1));
    }
}
