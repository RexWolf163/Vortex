using System;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Операции записи поля параметра: настройка, заполнение первичного, снимок, перенос «нейтральная копия →
    /// показанное», привязка и отвязка накопителя, приращение первичного на закрытии кадра, сброс производного к базе,
    /// запись итога пересчёта — каждая со своей проверкой вида, настройки и накопителя (И-П1, И-П2; отклонения О-29,
    /// О-59).
    /// </summary>
    /// <remarks>
    /// Публичные — операции владельца модели (Fighter v2): настройка, заполнение, снимок, перенос; остальные — только
    /// расчёт ядра. Поле без настройки при обращении — исключение. Сведения, арифметики пересчёта, выбора полей и
    /// событий здесь нет. Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    public static class ParameterFieldController
    {
        /// <summary>
        /// Записать несохраняемую настройку поля — при создании модели и повторно после загрузки. Повтор той же
        /// настройки — без эффекта
        /// </summary>
        /// <param name="field">Поле</param>
        /// <param name="config">Настройка</param>
        /// <exception cref="ArgumentException">Пустая настройка</exception>
        /// <exception cref="InvalidOperationException">Поле уже настроено иначе (О-29)</exception>
        public static void Configure(this ParameterField field, in ParameterFieldConfig config) =>
            field.SetConfig(config);

        /// <summary>
        /// Заполнить первичное значение. Допустимо в Загрузке и в Idle — в Idle только при создании модели (в Бою и в
        /// Idle изменения первичного — только кадром); в Бою и Сохранении — исключение
        /// </summary>
        /// <remarks>
        /// Операция владельца модели вне расчёта: из логик и тел капсул не звать — запись идёт мимо кадра, без
        /// изменения в кадре и без факта. Идущий расчёт операция не видит (контекста у неё нет): вызов изнутри расчёта
        /// обнаруживается только при привязанном к полю накопителе; в Idle с настоящим режимом владельца и без накопителя
        /// нарушение контракта не обнаруживается (О-106). Операции нужен только режим — владелец передаёт режим системы
        /// (<see cref="SystemState.Mode"/>), не сам объект режима.
        /// </remarks>
        /// <param name="field">Поле</param>
        /// <param name="mode">Текущий режим системы владельца (<see cref="SystemState.Mode"/>)</param>
        /// <param name="value">Первичное значение ×100</param>
        /// <exception cref="InvalidOperationException">Поле не настроено, режим Бой или Сохранение, привязан
        /// накопитель</exception>
        /// <exception cref="ArgumentException">Ресурс в целых единицах, а значение не кратно 100</exception>
        public static void FillPrimary(this ParameterField field, SystemMode mode, int value)
        {
            RequireConfigured(field);
            if (mode != SystemMode.Loading && mode != SystemMode.Idle)
                throw new InvalidOperationException(
                    $"Поле «{field.Config.Key}»: заполнение первичного недопустимо в режиме «{mode}».");
            if (field.Accumulator != null)
                throw new InvalidOperationException(
                    $"Поле «{field.Config.Key}»: заполнение первичного при привязанном накопителе (посреди кадра).");
            if (field.Config.Kind == ParameterKind.Resource && field.Config.WholeUnits && value % FixedPoint.Scale != 0)
                throw new ArgumentException(
                    $"Поле «{field.Config.Key}» в целых единицах: значение {value} (×100) не кратно 100.",
                    nameof(value));
            field.Primary = value;
        }

        /// <summary>
        /// Снимок поля для нейтральной копии: настройка, первичное, текущее производного
        /// </summary>
        /// <param name="field">Поле</param>
        /// <exception cref="InvalidOperationException">Поле не настроено или привязан накопитель (снимок посреди
        /// кадра)</exception>
        public static ParameterField Snapshot(this ParameterField field)
        {
            RequireConfigured(field);
            RequireNoAccumulator(field, "снимок");
            var copy = new ParameterField();
            copy.SetConfig(field.Config);
            copy.Primary = field.Primary;
            copy.SetCurrent(field.Current);
            return copy;
        }

        /// <summary>
        /// Перенести состояние поля нейтральной копии в поле показанной модели: первичное и текущее (О-66)
        /// </summary>
        /// <remarks>
        /// Операция владельца после действия, вне расчёта: из логик и тел капсул не звать — запись идёт мимо кадра, без
        /// факта. Режим и идущий расчёт не проверяются: вызов изнутри расчёта обнаруживается только при привязанном
        /// накопителе (О-106).
        /// </remarks>
        /// <param name="target">Поле показанной модели</param>
        /// <param name="source">Поле нейтральной копии</param>
        /// <exception cref="ArgumentNullException">Источник — null</exception>
        /// <exception cref="InvalidOperationException">Поле не настроено, настройки различны или привязан
        /// накопитель</exception>
        public static void CopyStateFrom(this ParameterField target, ParameterField source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            RequireConfigured(target);
            RequireConfigured(source);
            if (target.Config != source.Config)
                throw new InvalidOperationException(
                    $"Перенос поля: настройки различны («{target.Config.Key}» и «{source.Config.Key}»).");
            RequireNoAccumulator(target, "перенос");
            RequireNoAccumulator(source, "перенос");
            target.Primary = source.Primary;
            target.SetCurrent(source.Current);
        }

        /// <summary>
        /// Привязать накопитель текущего кадра
        /// </summary>
        /// <param name="field">Поле</param>
        /// <param name="acc">Накопитель</param>
        /// <exception cref="InvalidOperationException">Накопитель уже привязан</exception>
        internal static void AttachAccumulator(this ParameterField field, FieldAccumulator acc)
        {
            if (field.Accumulator != null)
                throw new InvalidOperationException($"Поле «{field.Config.Key}»: накопитель уже привязан.");
            field.Attach(acc);
        }

        /// <summary>
        /// Отвязать накопитель на закрытии кадра (очистка накопителя ТЗ 1.1)
        /// </summary>
        /// <param name="field">Поле</param>
        /// <exception cref="InvalidOperationException">Накопитель не привязан</exception>
        internal static void DetachAccumulator(this ParameterField field)
        {
            if (field.Accumulator == null)
                throw new InvalidOperationException($"Поле «{field.Config.Key}»: накопитель не привязан.");
            field.Detach();
        }

        /// <summary>
        /// Прибавить приращение к первичному на закрытии кадра
        /// </summary>
        /// <param name="field">Поле</param>
        /// <param name="delta">Приращение ×100 (уже округлено правилами сведения)</param>
        /// <param name="before">Первичное до ×100</param>
        /// <param name="after">Первичное после ×100</param>
        /// <exception cref="InvalidOperationException">Поле не настроено; накопитель не привязан или не
        /// запечатан</exception>
        /// <exception cref="OverflowException">Переполнение</exception>
        internal static void AddToPrimary(this ParameterField field, int delta, out int before, out int after)
        {
            RequireConfigured(field);
            var acc = field.Accumulator;
            if (acc == null || !acc.IsSealed)
                throw new InvalidOperationException(
                    $"Поле «{field.Config.Key}»: приращение первичного — только из запечатанного накопителя кадра.");
            before = field.Primary;
            after = checked(before + delta);
            field.Primary = after;
        }

        /// <summary>
        /// Сбросить производное к базе: текущее := первичное. У ресурса — без эффекта (ТЗ 2.3 п.1)
        /// </summary>
        /// <param name="field">Поле</param>
        /// <exception cref="InvalidOperationException">Поле не настроено</exception>
        internal static void ResetToBase(this ParameterField field)
        {
            RequireConfigured(field);
            if (field.Config.Kind == ParameterKind.Derived)
                field.SetCurrent(field.Primary);
        }

        /// <summary>
        /// Записать итог пересчёта в текущее производного (И-П1: пишет только пересчёт)
        /// </summary>
        /// <param name="field">Поле</param>
        /// <param name="value">Текущее ×100</param>
        /// <exception cref="InvalidOperationException">Поле не настроено или ресурс</exception>
        internal static void SetDerivedCurrent(this ParameterField field, int value)
        {
            RequireConfigured(field);
            if (field.Config.Kind != ParameterKind.Derived)
                throw new InvalidOperationException(
                    $"Поле «{field.Config.Key}» — ресурс: текущее значение ресурса пересчётом не пишется.");
            field.SetCurrent(value);
        }

        private static void RequireConfigured(ParameterField field)
        {
            if (!field.IsConfigured)
                throw new InvalidOperationException("Поле параметра не настроено (О-29).");
        }

        private static void RequireNoAccumulator(ParameterField field, string operation)
        {
            if (field.Accumulator != null)
                throw new InvalidOperationException(
                    $"Поле «{field.Config.Key}»: {operation} при привязанном накопителе (посреди кадра).");
        }
    }
}
