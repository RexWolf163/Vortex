using System;
using System.Collections.Generic;
using Vortex.BattleSystem.BuffSystemV2.Abstractions;
using Vortex.BattleSystem.BuffSystemV2.Model;
using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.BuffSystemV2.Controllers
{
    /// <summary>
    /// Реализация участника расчёта для носителей баффов (ТЗ 1.1 «Контракт участник расчёта», 2.3 п.5): реакторы —
    /// капсулы действующих не отключённых экземпляров; опрашиваемые — всех не отключённых (включая недействующие при
    /// Ignore: их длительности идут), на выходе из боя — и отключённых (О-93); пересчёт — поля носителя и капсулы участвующих (в бою — действующие не
    /// отключённые, вне боя — из них только с модификаторами вне боя). Всё — в порядке наложения. Состояния нет.
    /// </summary>
    /// <remarks>
    /// Модель, не реализующая <see cref="IBuffCarrier"/>, — исключение: участник для моделей без баффов или составной
    /// участник — забота владельца расчёта (Battle v2). Режим не фильтрует реакции (отклонение О-63). Капсул не
    /// вызывает — только собирает ссылки. Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    public sealed class BuffCalculationParticipant : ICalculationParticipant
    {
        /// <summary>Участник без состояния — один экземпляр на владельца расчёта</summary>
        public BuffCalculationParticipant()
        {
        }

        /// <summary>
        /// Добавить капсулы действующих не отключённых экземпляров в порядке наложения (для update)
        /// </summary>
        /// <param name="model">Модель носителя баффов</param>
        /// <param name="buffer">Буфер вызывающего; очищает вызывающий</param>
        /// <exception cref="ArgumentException">Модель не носитель баффов</exception>
        /// <exception cref="InvalidOperationException">Экземпляр не связан (О-49)</exception>
        public void CollectReactors(object model, List<CapsuleRef> buffer)
        {
            var set = RequireCarrier(model).Buffs;
            for (var i = 0; i < set.Count; i++)
            {
                var instance = set.Get(i);
                var built = BuffInstanceController.RequireBound(instance);
                if (instance.IsActive && !instance.Disabled)
                    buffer.Add(new CapsuleRef(built.Capsule, model, instance.Id));
            }
        }

        /// <summary>
        /// Добавить капсулы всех не отключённых экземпляров в порядке наложения (моменты хода и круга, граница боя,
        /// такт Idle); на выходе из боя — всех экземпляров, включая отключённые: обнуляемые и индицированные отключённые
        /// снимаются правилами без логик снятия, прочие отключённые капсула пропускает (О-93)
        /// </summary>
        /// <param name="model">Модель носителя баффов</param>
        /// <param name="kind">Вид опроса; <see cref="CallKind.BattleExit"/> — с отключёнными</param>
        /// <param name="buffer">Буфер вызывающего; очищает вызывающий</param>
        /// <exception cref="ArgumentException">Модель не носитель баффов</exception>
        /// <exception cref="InvalidOperationException">Экземпляр не связан (О-49)</exception>
        public void CollectPolled(object model, CallKind kind, List<CapsuleRef> buffer)
        {
            var set = RequireCarrier(model).Buffs;
            var withDisabled = kind == CallKind.BattleExit;
            for (var i = 0; i < set.Count; i++)
            {
                var instance = set.Get(i);
                var built = BuffInstanceController.RequireBound(instance);
                if (withDisabled || !instance.Disabled)
                    buffer.Add(new CapsuleRef(built.Capsule, model, instance.Id));
            }
        }

        /// <summary>
        /// Добавить поля носителя и капсулы участвующих в пересчёте экземпляров в порядке наложения
        /// </summary>
        /// <param name="model">Модель носителя баффов</param>
        /// <param name="fields">Буфер полей; очищает вызывающий</param>
        /// <param name="capsules">Буфер капсул; очищает вызывающий</param>
        /// <param name="outOfBattle">Пересчёт вне боя: участвуют только экземпляры с модификаторами вне боя</param>
        /// <exception cref="ArgumentException">Модель не носитель баффов</exception>
        /// <exception cref="InvalidOperationException">Экземпляр не связан (О-49)</exception>
        public void CollectRecalc(object model, List<ParameterField> fields, List<CapsuleRef> capsules,
            bool outOfBattle)
        {
            var carrier = RequireCarrier(model);
            carrier.CollectFields(fields);
            var set = carrier.Buffs;
            for (var i = 0; i < set.Count; i++)
            {
                var instance = set.Get(i);
                var built = BuffInstanceController.RequireBound(instance);
                if (!instance.IsActive || instance.Disabled)
                    continue;
                if (outOfBattle && !built.ModifiersOutOfBattle)
                    continue;
                capsules.Add(new CapsuleRef(built.Capsule, model, instance.Id));
            }
        }

        private static IBuffCarrier RequireCarrier(object model) =>
            model as IBuffCarrier ?? throw new ArgumentException(
                $"Модель «{model}» не носитель баффов: участник расчёта для неё — забота владельца расчёта.",
                nameof(model));
    }
}
