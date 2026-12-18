using System;
using Vortex.BattleSystem.CoreV2.Model.Enums;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Числовое свойство модели участника расчёта: первичное значение ×100 (сохраняется), несохраняемые настройка поля,
    /// текущее значение производного ×100 и накопитель текущего кадра. Только состояние: правила сведения, пересчёта и
    /// проверки настройки — итерация 5.
    /// </summary>
    /// <remarks>
    /// Сохраняется только <see cref="Primary"/> (отклонение О-29). Настройку задаёт владелец модели при создании поля и
    /// повторно после загрузки; снимок поля копирует настройку. Текущее значение ресурса совпадает с первичным;
    /// текущее значение производного пишет только пересчёт. Запись — только операциями расчёта (мутаторы внутренние).
    /// </remarks>
    [POCO]
    public sealed class ParameterField
    {
        private ParameterFieldConfig _config;
        private int _current;
        private FieldAccumulator _accumulator;

        /// <summary>Пустое поле без настройки</summary>
        public ParameterField()
        {
        }

        /// <summary>Несохраняемая настройка поля; <c>default</c> — не задана</summary>
        public ParameterFieldConfig Config => _config;

        /// <summary>Настройка задана</summary>
        public bool IsConfigured => !_config.IsNone;

        /// <summary>
        /// Первичное значение ×100: у производного — чистая база, у ресурса — само значение. Сохраняется.
        /// </summary>
        public int Primary { get; internal set; }

        /// <summary>
        /// Текущее значение ×100: у ресурса — первичное, у производного — итог последнего пересчёта. Не сохраняется.
        /// До настройки значение не определено (0) — читатель проверяет <see cref="IsConfigured"/>.
        /// </summary>
        public int Current => _config.Kind == ParameterKind.Resource ? Primary : _current;

        /// <summary>Накопитель текущего кадра; вне кадра — null. Не сохраняется.</summary>
        public FieldAccumulator Accumulator => _accumulator;

        /// <summary>
        /// Записать настройку поля. Повтор той же настройки — без эффекта (наложение после загрузки); другая настройка у
        /// уже настроенного поля — исключение (О-29)
        /// </summary>
        /// <param name="config">Настройка</param>
        /// <exception cref="ArgumentException">Пустая настройка</exception>
        /// <exception cref="InvalidOperationException">Поле уже настроено иначе</exception>
        internal void SetConfig(in ParameterFieldConfig config)
        {
            if (config.IsNone)
                throw new ArgumentException("Настройка поля не задана.", nameof(config));
            if (IsConfigured && _config != config)
                throw new InvalidOperationException(
                    $"Поле «{_config.Key}» уже настроено иначе — перенастройка запрещена.");
            _config = config;
        }

        /// <summary>Записать текущее значение производного ×100</summary>
        /// <param name="value">Значение ×100</param>
        internal void SetCurrent(int value) => _current = value;

        /// <summary>Привязать накопитель текущего кадра</summary>
        /// <param name="accumulator">Накопитель</param>
        internal void Attach(FieldAccumulator accumulator) => _accumulator = accumulator;

        /// <summary>Отвязать накопитель</summary>
        internal void Detach() => _accumulator = null;
    }
}
