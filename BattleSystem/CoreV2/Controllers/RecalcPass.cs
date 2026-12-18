using System;
using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Пересчёт одного участника без ворот стека (ТЗ 2.3; И-П1, И-П5, И-Р4; отклонения О-46, О-92, О-96 Б8-9, Б8-13):
    /// сбор полей и капсул участвующих носителей → лист пересчёта → сброс производных к базе → проходы в порядке из
    /// настроек (каждая капсула — под записью капсулы с видом прохода) → итог поля одним округлением, запись текущего
    /// производного, изменения в кадр (если дан) → закрыть лист. Признак «вне боя» передаёт вызывающий: по режиму — из
    /// <see cref="CallModeRules.IsOutOfBattle"/> (одно место правила), выход из боя — явно (О-46).
    /// </summary>
    /// <remarks>
    /// Ворот корневой операции, отметок и свёртки здесь нет: ворота — у <see cref="CalculationRunController.Recalculate"/>,
    /// <see cref="CalculationRunController.RequestRecalc"/> и границы боя (<see cref="BattleBoundaryController"/>),
    /// отметки и их сброс — у закрытия кадра (<see cref="FrameCycle"/>), арифметика итога — у листа пересчёта
    /// (<see cref="RecalcSheetController"/>). Проходы входы не меняют (И-Р4): вложенный вызов и отметка на пересчёт из
    /// прохода — исключение, повторный вход в пересчёт — исключение открытого листа. Буферы — по уровню «стек +
    /// глубина кадров» (О-92). Отката через <c>try/finally</c> нет: исключение оставляет лист открытым — контекст
    /// испорчен (О-35). Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    internal static class RecalcPass
    {
        /// <summary>
        /// Пересчитать участника
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="participant">Модель участника</param>
        /// <param name="outOfBattle">Пересчёт вне боя: участвуют только носители с модификаторами вне боя</param>
        /// <param name="frame">Кадр, в который пишутся изменения текущего производного (закрытие кадра); вне кадра —
        /// null</param>
        /// <remarks>
        /// Зовут закрытие кадра (отмеченные участники), <see cref="CalculationRunController.Recalculate"/>, немедленная
        /// ветка <see cref="CalculationRunController.RequestRecalc"/> и граница боя — под записью вызова владельца или
        /// внутри кадра. Изменения пересчёта в кадре — только поля, текущее которых изменилось (признак «пересчёт»).
        /// </remarks>
        /// <exception cref="InvalidOperationException">Лист пересчёта уже открыт (повторный вход); поле участника не
        /// настроено или собрано дважды; исключения капсул проходов</exception>
        /// <exception cref="OverflowException">Переполнение при сведении проходов</exception>
        internal static void Run(CalculationContext ctx, object participant, bool outOfBattle, ReactionFrame frame)
        {
            var level = ctx.BufferLevel();
            var fields = ctx.Buffers.RentFields(level);
            var capsules = ctx.Buffers.RentCapsules(level);
            ctx.Participant.CollectRecalc(participant, fields, capsules, outOfBattle);
            var sheet = ctx.Sheet;
            sheet.Begin(fields);

            // «Было» — заготовками изменений в конце списка кадра: без отдельного буфера и выделений
            var changes = frame?.Changes;
            var changesStart = changes?.Count ?? 0;
            for (var i = 0; i < fields.Count; i++)
            {
                var field = fields[i];
                if (changes != null && field.Config.Kind == ParameterKind.Derived)
                    changes.Add(new FieldChange(participant, field, field.Current, field.Current, true));
                field.ResetToBase();
            }

            RunPass(ctx, ctx.Order.First, participant, capsules);
            RunPass(ctx, ctx.Order.Second, participant, capsules);

            var multipliers = ctx.Buffers.RentMultipliers(level);
            var next = changesStart;
            for (var i = 0; i < fields.Count; i++)
            {
                var field = fields[i];
                if (field.Config.Kind != ParameterKind.Derived)
                    continue;
                var value = sheet.ResultOf(i, ctx.Order, multipliers);
                field.SetDerivedCurrent(value);
                if (changes == null)
                    continue;
                changes[next] = new FieldChange(participant, field, changes[next].Before, value, true);
                next++;
            }

            if (changes != null)
                DropUnchanged(changes, changesStart);
            sheet.End();
        }

        /// <summary>Капсулы участвующих носителей на один проход — под записью капсулы с видом прохода</summary>
        private static void RunPass(CalculationContext ctx, ModifierPass pass, object participant,
            List<CapsuleRef> capsules)
        {
            var kind = KindOf(pass);
            for (var i = 0; i < capsules.Count; i++)
                CapsuleInvocation.Invoke(ctx, kind, capsules[i], participant, Array.Empty<object>(), null, 0);
        }

        /// <summary>Вид обращения прохода</summary>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестный проход</exception>
        private static CallKind KindOf(ModifierPass pass) => pass switch
        {
            ModifierPass.Additive => CallKind.RecalcAdditive,
            ModifierPass.Multiplicative => CallKind.RecalcMultiplicative,
            _ => throw new ArgumentOutOfRangeException(nameof(pass), pass, "Неизвестный проход модификаторов.")
        };

        /// <summary>Убрать заготовки без изменения (до = после) с номера <paramref name="start"/>, порядок сохраняется</summary>
        private static void DropUnchanged(List<FieldChange> changes, int start)
        {
            var write = start;
            for (var read = start; read < changes.Count; read++)
            {
                var change = changes[read];
                if (change.Before == change.After)
                    continue;
                changes[write] = change;
                write++;
            }

            changes.RemoveRange(write, changes.Count - write);
        }
    }
}
