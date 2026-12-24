using System;
using Vortex.BattleSystem.Examples.CombatMath.Bus;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model.Enums;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Пересчёт характеристик: записывает пешке характеристики с учётом действующих сейчас черт и урезает здоровье и ману
    /// до их максимумов. Служебная логика пакета: в слот-списки не входит, один общий экземпляр.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Работает отдельным корнем, после корня наложения, снятия, отключения или включения: внутри него состав черт
    /// ещё прежний.</item>
    /// <item>Пишет только отличия, поэтому лишний пересчёт безвреден.</item>
    /// <item>Ресурс урезает здесь же, в том же кадре: проверка лимитов урезает только ресурс, который в кадре менялся, а
    /// нетронутый выше максимума считает ошибкой. Выросший максимум ресурс не добавляет.</item>
    /// </list>
    /// </remarks>
    internal sealed class CharacteristicRecalcLogic : SlotLogic
    {
        /// <summary>Общий экземпляр</summary>
        internal static readonly CharacteristicRecalcLogic Instance = new();

        private CharacteristicRecalcLogic()
        {
        }

        /// <inheritdoc />
        public override Type SourceType => null;

        /// <inheritdoc />
        public override Type TargetType => typeof(ExamplePawn);

        /// <inheritdoc />
        public override string Description => "Пересчитать характеристики пешки (служебная логика баффов).";

        /// <summary>Записанные характеристики пешки расходятся с расчётом по её действующим чертам</summary>
        /// <param name="pawn">Пешка</param>
        internal static bool IsOutdated(ExamplePawn pawn)
        {
            foreach (var key in CombatMathBus.GetCharacteristicKeys(pawn))
                if (pawn.GetParameter(key).ValueInFrame() != CombatMathBus.GetCharacteristic(pawn, key))
                    return true;
            return false;
        }

        /// <summary>Записать характеристики, затем урезать ресурсы до новых максимумов</summary>
        /// <param name="context">Вход капсулы; цель — пешка</param>
        protected override void ExecuteCapsule(in CapsuleContext context)
        {
            var pawn = (ExamplePawn)context.Target;
            foreach (var key in CombatMathBus.GetCharacteristicKeys(pawn))
                pawn.GetParameter(key).WriteValueTarget(CombatMathBus.GetCharacteristic(pawn, key), in context);

            foreach (var parameter in pawn.Parameters)
            {
                if (parameter.Kind != ParameterKind.Resource || parameter.Limiter == null)
                    continue;
                var limit = parameter.Limiter.ValueInFrame();
                if (parameter.ValueInFrame() > limit)
                    parameter.WriteValueTarget(limit, in context);
            }
        }
    }
}
