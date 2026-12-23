using System;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.ImpactWaveSystem.Controllers;

namespace Vortex.BattleSystem.Traits.Logics
{
    /// <summary>
    /// Служебная логика стартовых значений: в капсуле корня наложения дописывает в накопители полей новичка стартовые
    /// значения их объявлений. Так новая черта входит в расчёт с нулевыми полями, а значения получает своим корнем.
    /// </summary>
    /// <remarks>
    /// Логика пакета, а не пресета: в слот-списки не добавляется, не сериализуется, видов обращения не объявляет — её
    /// отдаёт первой сам экземпляр черты на «наложение»; вызывает её капсула основы. Один общий экземпляр без состояния.
    /// Нулевые стартовые значения не пишутся. Подпись записи — подпись кадра («черта + наложение»).
    /// </remarks>
    internal sealed class StartValuesLogic : SlotLogic
    {
        /// <summary>Общий экземпляр</summary>
        internal static readonly StartValuesLogic Instance = new();

        private StartValuesLogic()
        {
        }

        /// <inheritdoc />
        public override Type SourceType => null;

        /// <inheritdoc />
        public override Type TargetType => null;

        /// <inheritdoc />
        public override string Description => "Стартовые значения полей черты при наложении (служебная логика пакета).";

        /// <summary>Дописать стартовые значения в накопители полей черты-исполнителя</summary>
        /// <param name="context">Вход капсулы корня наложения</param>
        /// <exception cref="InvalidOperationException">Исполнитель — не черта пакета или цель — не её владелец</exception>
        protected override void ExecuteCapsule(in CapsuleContext context)
        {
            if (context.Metadata.Executor is not TraitInstance trait)
                throw new InvalidOperationException(
                    $"Стартовые значения полей: исполнитель {context.Metadata.Executor} — не черта пакета.");
            if (!ReferenceEquals(context.Target, trait.Owner))
                throw new InvalidOperationException(
                    $"Стартовые значения полей черты {trait}: цель {context.Target} — не её владелец.");

            foreach (var field in trait.Fields)
            {
                var start = field.Declaration.StartValue;
                if (start != 0)
                    field.Field.AddAccumulator(start, context.Signature);
            }
        }
    }
}
