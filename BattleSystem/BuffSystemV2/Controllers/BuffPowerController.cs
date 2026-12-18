using System;
using Vortex.BattleSystem.BuffSystemV2.Logics;
using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Controllers;

namespace Vortex.BattleSystem.BuffSystemV2.Controllers
{
    /// <summary>
    /// Правило силы баффа (И-Б4, И-Б5): запись логикой по матрице записи, сила не меньше 0; изменение отмечает
    /// носителя на пересчёт; ноль открывает клапан снятия правилами.
    /// </summary>
    /// <remarks>
    /// Пересчёта «действует» группы Ignore здесь нет: он — в конце вызова капсулы (итерация 8); до конца вызова
    /// соседние логики видят прежнее «действует». Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    public static class BuffPowerController
    {
        /// <summary>
        /// Записать силу своего экземпляра. Равная текущей — без эффекта
        /// </summary>
        /// <param name="state">Состояние доступа логики</param>
        /// <param name="call">Вход текущего обращения; носитель отмечается на пересчёт</param>
        /// <param name="power">Сила ×100, не меньше 0</param>
        /// <exception cref="InvalidOperationException">Вид обращения не допускает записи силы</exception>
        /// <exception cref="ArgumentOutOfRangeException">Сила меньше 0</exception>
        public static void SetPower(this in BuffLogicState state, in CapsuleCall call, int power)
        {
            var ctx = call.Context;
            CallWriteMatrix.RequirePower(ctx);
            if (!BuffInstanceController.IsValidPower(power))
                throw new ArgumentOutOfRangeException(nameof(power), power, "Сила баффа не может быть меньше 0.");
            var instance = state.Instance;
            if (instance.Power == power)
                return;
            instance.Power = power;
            ctx.MarkRecalc(call.Bearer);
            instance.ApplyZeroPowerRule(ctx);
        }
    }
}
