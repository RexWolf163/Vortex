using System;
using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;
using Vortex.BattleSystem.CoreV2.Settings;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Операции листа пересчёта (О-21, О-22; запрос на изменение №5): начать лист по полям участника, принять
    /// модификатор прохода от логики (проход — по вершине стека вызовов), выдать итог поля (база + аддитивные +
    /// множители в порядке проходов, одно округление), закрыть лист.
    /// </summary>
    /// <remarks>
    /// Публична только сдача модификатора — её зовут логики потребителей. Вызова капсул и проходов, сброса к базе и
    /// записи в поле здесь нет — это пересчёт ядра: вне кадра (<see cref="CalculationRunController.Recalculate"/>), на
    /// закрытии кадра (<see cref="CalculationRunController"/>) и на границе боя (<see cref="BattleBoundaryController"/>).
    /// Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    public static class RecalcSheetController
    {
        /// <summary>
        /// Начать лист пересчёта по полям. Поля уникальны по ссылке: составной участник расчёта обязан убирать дубли
        /// полей (поле, собранное дважды, — исключение)
        /// </summary>
        /// <param name="sheet">Лист контекста</param>
        /// <param name="fields">Поля пересчёта в порядке сбора</param>
        /// <exception cref="InvalidOperationException">Лист уже открыт (повторный вход), поле не настроено или
        /// повторяется</exception>
        internal static void Begin(this RecalcSheet sheet, List<ParameterField> fields)
        {
            if (sheet.IsOpen)
                throw new InvalidOperationException("Лист пересчёта уже открыт: пересчёт повторно не входит.");
            for (var i = 0; i < fields.Count; i++)
            {
                if (!fields[i].IsConfigured)
                    throw new InvalidOperationException("Пересчёт: поле параметра не настроено (О-29).");
                for (var j = 0; j < i; j++)
                    if (ReferenceEquals(fields[j], fields[i]))
                        throw new InvalidOperationException(
                            $"Пересчёт: поле «{fields[i].Config.Key}» собрано дважды — участник обязан убирать дубли.");
            }
            for (var i = 0; i < fields.Count; i++)
            {
                sheet.Fields.Add(fields[i]);
                sheet.Additive.Add(0);
            }

            sheet.IsOpen = true;
        }

        /// <summary>
        /// Сдать модификатор своего прохода пересчёта для поля производного: в аддитивном проходе — величина ×
        /// коэффициент (шкала 10⁴), в мультипликативном — множитель «1 + процент × коэффициент» (шкала 10⁶). Сведение
        /// и одно округление — после обоих проходов
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="field">Поле производного участника</param>
        /// <param name="value">Величина ×100 (аддитивный проход) или процент ×100 (мультипликативный)</param>
        /// <param name="coefficient">Коэффициент ×100 (например, сила баффа; 100 = 1)</param>
        /// <remarks>
        /// Только внутри вызова — прохода пересчёта, который кладёт пересчёт ядра; владелец модификаторы не сдаёт: его
        /// вклады — внутри своего корневого кадра (<see cref="CalculationRunController.RunRoot"/>).
        /// </remarks>
        /// <exception cref="InvalidOperationException">Текущий вызов — не проход пересчёта; поле не в листе или
        /// ресурс</exception>
        /// <exception cref="OverflowException">Переполнение</exception>
        public static void SubmitModifier(this CalculationContext ctx, ParameterField field, int value, int coefficient)
        {
            CallWriteMatrix.RequirePassModifier(ctx);
            var sheet = ctx.Sheet;
            var index = IndexOf(sheet, field);
            if (index < 0)
                throw new InvalidOperationException("Модификатор прохода: поле не входит в лист пересчёта.");
            if (field.Config.Kind != ParameterKind.Derived)
                throw new InvalidOperationException(
                    $"Модификатор прохода: поле «{field.Config.Key}» — ресурс, пересчёт его не меняет (И-П1).");
            var kind = ctx.TopCall().Kind;
            if (kind == CallKind.RecalcAdditive)
            {
                sheet.Additive[index] = checked(sheet.Additive[index] + FixedPoint.Weighted(value, coefficient));
                return;
            }

            sheet.Multipliers.Add(FixedPoint.Multiplier(value, coefficient));
            sheet.MultiplierOwners.Add(index);
        }

        /// <summary>
        /// Итог поля листа — текущее значение производного одним округлением до шага поля
        /// </summary>
        /// <param name="sheet">Лист</param>
        /// <param name="index">Номер поля в листе</param>
        /// <param name="order">Порядок проходов</param>
        /// <param name="multipliers">Заимствованный буфер множителей; очищается и заполняется операцией</param>
        /// <returns>Текущее ×100</returns>
        /// <exception cref="InvalidOperationException">Лист не открыт или поле — ресурс</exception>
        /// <exception cref="OverflowException">Переполнение</exception>
        internal static int ResultOf(this RecalcSheet sheet, int index, ModifierOrder order, List<long> multipliers)
        {
            if (!sheet.IsOpen)
                throw new InvalidOperationException("Лист пересчёта не открыт.");
            var field = sheet.Fields[index];
            if (field.Config.Kind != ParameterKind.Derived)
                throw new InvalidOperationException(
                    $"Итог пересчёта: поле «{field.Config.Key}» — ресурс, пересчёт его не меняет (И-П1).");
            multipliers.Clear();
            for (var i = 0; i < sheet.Multipliers.Count; i++)
                if (sheet.MultiplierOwners[i] == index)
                    multipliers.Add(sheet.Multipliers[i]);
            var product = MultiplierFold.Fold(multipliers);
            return RecalcRules.Combine(field.Primary, sheet.Additive[index], product, order, field.Config.WholeUnits);
        }

        /// <summary>
        /// Закрыть и очистить лист пересчёта
        /// </summary>
        /// <param name="sheet">Лист</param>
        /// <exception cref="InvalidOperationException">Лист не открыт</exception>
        internal static void End(this RecalcSheet sheet)
        {
            if (!sheet.IsOpen)
                throw new InvalidOperationException("Лист пересчёта не открыт.");
            sheet.Fields.Clear();
            sheet.Additive.Clear();
            sheet.Multipliers.Clear();
            sheet.MultiplierOwners.Clear();
            sheet.IsOpen = false;
        }

        private static int IndexOf(RecalcSheet sheet, ParameterField field)
        {
            if (!sheet.IsOpen)
                return -1;
            for (var i = 0; i < sheet.Fields.Count; i++)
                if (ReferenceEquals(sheet.Fields[i], field))
                    return i;
            return -1;
        }
    }
}
