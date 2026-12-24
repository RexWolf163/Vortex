using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Параметр пешки: строка карты и поля ImpactWave по виду. <see cref="Value"/> — значение для расчётов: игровое у
    /// обычного и ограничителя, единственное у ресурса. <see cref="Pure"/> — чистое значение обычного и ограничителя; у
    /// ресурса его нет. Счётчики — не параметры: они живут в действии. Поля создаются один раз и не пересоздаются: ImpactWave узнаёт поле
    /// по ссылке. Пересчёта и записи значений здесь нет — значения меняет только ImpactWave.
    /// </summary>
    public sealed class Parameter
    {
        /// <summary>Параметр с начальными значениями; у ресурса чистое значение не используется</summary>
        internal Parameter(ParameterDefinition definition, long value, long pure)
        {
            Definition = definition;
            Value = new ImpactField(value);
            Pure = definition.HasPure ? new ImpactField(pure) : null;
            Current = new ParameterValue(value);
        }

        /// <summary>Строка карты параметров</summary>
        public ParameterDefinition Definition { get; }

        /// <summary>Ключ параметра</summary>
        public string Key => Definition.Key;

        /// <summary>Вид параметра</summary>
        public ParameterKind Kind => Definition.Kind;

        /// <summary>Значение для расчётов: игровое (обычный, ограничитель) или единственное (ресурс)</summary>
        public ImpactField Value { get; }

        /// <summary>
        /// Оракул: ожидаемое значение для расчётов. Признак превью поднят — итог превью, опущен — настоящее значение
        /// </summary>
        /// <remarks>
        /// То же число, что <see cref="ImpactField.Value"/> поля <see cref="Value"/>. Настоящее значение независимо от
        /// признака — <see cref="ImpactField.RealValue"/> того же поля. Накопитель идущего кадра не входит.
        /// </remarks>
        /// <returns>Значение ×100</returns>
        public long GetPreview() => Value.Value;

        /// <summary>
        /// Реактивное значение для показа: то же число, что <see cref="GetPreview"/>, но обновляется после каждого корня и
        /// при опускании признака превью, а не с каждым кадром
        /// </summary>
        /// <remarks>
        /// Для интерфейса: подписка — <c>OnUpdate</c>, начальное число — <c>Value</c>. Расчёты читают <see cref="Value"/>.
        /// Исключение подписчика срывает завершение корня, как и у подписчиков самого корня.
        /// </remarks>
        public ParameterValue Current { get; }

        /// <summary>Чистое значение без модификаторов; у ресурса — null</summary>
        public ImpactField Pure { get; }

        /// <summary>Ограничитель ресурса; у остальных видов — null</summary>
        public Parameter Limiter { get; internal set; }
    }
}
