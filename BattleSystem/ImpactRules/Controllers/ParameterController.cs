using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Core.ImpactWaveSystem.Controllers;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Операции параметров пешки: чтение значений с накопителем текущего кадра и запись цели разницей. Начальные
    /// значения задаёт конструктор пешки. Правил сведения модификаторов здесь нет — их решают логики периферии.
    /// </summary>
    public static class ParameterController
    {
        /// <summary>Чистое значение с накопителем текущего кадра; у ресурса — значение с накопителем</summary>
        /// <param name="parameter">Параметр</param>
        public static long PureInFrame(this Parameter parameter) => InFrame(parameter.Pure ?? parameter.Value);

        /// <summary>Значение для расчётов с накопителем текущего кадра</summary>
        /// <param name="parameter">Параметр</param>
        public static long ValueInFrame(this Parameter parameter) => InFrame(parameter.Value);

        private static long InFrame(ImpactField field) => field.Value + field.Accumulator;

        /// <summary>
        /// Записать цель значения для расчётов разницей «цель − (значение + накопитель)» подписью логики. Только в фазе
        /// капсул.
        /// </summary>
        /// <param name="parameter">Параметр цели</param>
        /// <param name="target">Целевое значение ×100</param>
        /// <param name="context">Вход логики в фазе капсул — подпись записи; логика не хранит контекст дольше вызова</param>
        public static void WriteValueTarget(this Parameter parameter, long target, in CapsuleContext context)
        {
            var delta = target - parameter.ValueInFrame();
            if (delta != 0)
                parameter.Value.AddAccumulator(delta, context.Signature);
        }
    }
}
