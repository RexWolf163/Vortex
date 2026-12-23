using System;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.LogicBase.Controllers;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Controllers;

namespace Vortex.BattleSystem.Examples.LogicBase.Logics
{
    /// <summary>
    /// Валидатор итога кадра по лимиту ресурса — логика слота валидатора основы (приоритет 0, последним у пешки). По
    /// карте пешки: каждый ресурс с ограничителем, оказавшийся выше значения ограничителя в кадре, урезается до него,
    /// если накопитель ресурса в кадре не пуст; если пуст — урезать нечем, это нарушение контракта лимита (логика,
    /// снизившая ограничитель, сама урезает ресурс).
    /// </summary>
    /// <remarks>
    /// Работает в каждом кадре, включая подготовку и рождение; пешка без ресурсов (Наблюдатель) — без действий. Пишет
    /// только накопитель ресурса своей пешки и только вниз; чистую базу не трогает, корней и кадров не ставит.
    /// Нарушение — в каждом кадре, где оно видно: строгий режим настроек Logic base — исключение (сбой расчёта),
    /// мягкий — ошибка в лог, обход продолжается. Флаг читается только при нарушении; логика ничего не хранит.
    /// </remarks>
    [Serializable, Preserve]
    internal sealed class ResourceLimitValidator : ValidatorLogic
    {
        /// <inheritdoc />
        public override Type SourceType => null;

        /// <inheritdoc />
        public override Type TargetType => null;

        /// <inheritdoc />
        public override string Description => "Итог кадра: ресурс не выше своего ограничителя.";

        /// <summary>Урезание ресурсов пешки до ограничителей; нарушение контракта лимита — по флагу строгости</summary>
        /// <param name="context">Вход реакции: пешка — проверяемая, подпись — валидатора</param>
        /// <exception cref="InvalidOperationException">Нарушение в строгом режиме; нет ассета настроек</exception>
        protected override void ExecuteReaction(in ReactionContext context)
        {
            foreach (var parameter in context.OwnerPawn.Parameters)
            {
                if (parameter.Kind != ParameterKind.Resource || parameter.Limiter == null)
                    continue;

                var value = parameter.ValueInFrame();
                var limit = parameter.Limiter.ValueInFrame();
                if (value <= limit)
                    continue;

                if (parameter.Value.Accumulator != 0)
                    parameter.Value.SetAccumulator(limit - parameter.Value.Value, context.Signature);
                else
                    ReportViolation(in context, parameter, value, limit);
            }
        }

        private static void ReportViolation(in ReactionContext context, Parameter resource, long value, long limit)
        {
            var message = $"Лимит ресурса: пешка {context.OwnerPawn}, «{resource.Key}» = {value} выше " +
                          $"«{resource.Limiter.Key}» = {limit} в кадре «{context.Metadata.CallKind}», " +
                          "а ресурс в кадре не менялся — логика, снизившая ограничитель, не урезала ресурс.";
            if (LogicBaseSettingsController.Get().Strict)
                throw new InvalidOperationException(message);
            LogicBaseTools.Error(message);
        }
    }
}
