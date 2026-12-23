using System;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.CombatMath.Abstractions;

namespace Vortex.BattleSystem.Examples.CombatMath.Logics
{
    /// <summary>
    /// Комплектная проверка шанса: одна кость на 100 граней; «да», если выпало не больше шанса.
    /// </summary>
    /// <remarks>
    /// Рассчитана на логику броска боя «сумма костей». Имя типа заморожено данными ассета: перенос — только с
    /// <c>[MovedFrom]</c>.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class DefaultChanceCheck : ChanceCheck
    {
        private const byte Faces = 100;

        /// <summary>Описание правила и требования к логике броска</summary>
        public override string Description =>
            "Одна кость на 100 граней: «да», если выпало не больше шанса. Нужна логика броска боя «сумма костей». " +
            "Результат вне 1–100 — ошибка расчёта; другое распределение внутри 1–100 обнаружить нельзя.";

        /// <inheritdoc />
        /// <exception cref="InvalidOperationException">Бросок дал число вне 1–100</exception>
        protected internal override bool Check(int percent, Func<byte[], byte> roll)
        {
            var result = roll(new[] { Faces });
            if (result is < 1 or > Faces)
                throw new InvalidOperationException(
                    $"{nameof(DefaultChanceCheck)}: бросок дал {result} вместо числа от 1 до {Faces} — в настройках боя " +
                    "выбрана другая логика броска.");
            return result <= percent;
        }
    }
}
