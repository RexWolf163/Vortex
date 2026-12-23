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
        }

        /// <summary>Строка карты параметров</summary>
        public ParameterDefinition Definition { get; }

        /// <summary>Ключ параметра</summary>
        public string Key => Definition.Key;

        /// <summary>Вид параметра</summary>
        public ParameterKind Kind => Definition.Kind;

        /// <summary>Значение для расчётов: игровое (обычный, ограничитель) или единственное (ресурс)</summary>
        public ImpactField Value { get; }

        /// <summary>Чистое значение без модификаторов; у ресурса — null</summary>
        public ImpactField Pure { get; }

        /// <summary>Ограничитель ресурса; у остальных видов — null</summary>
        public Parameter Limiter { get; internal set; }
    }
}
