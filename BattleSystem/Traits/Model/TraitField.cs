using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.Traits.Model
{
    /// <summary>
    /// Значение объявленного поля черты: строка объявления (ключ и стартовое значение) и управляемое поле ImpactWave,
    /// созданное один раз на всё время жизни экземпляра черты — ImpactWave узнаёт поле по ссылке.
    /// </summary>
    /// <remarks>
    /// Свойства не меняются. Начальное значение поля задаётся при создании: у нового экземпляра — 0 (стартовые значения
    /// вносит его корень наложения), у восстановленного — из снимка. Дальше значение меняют только кадры ImpactWave
    /// (логики через накопители).
    /// </remarks>
    internal sealed class TraitField
    {
        /// <summary>Значение поля по строке объявления; поле ImpactWave создаётся новым</summary>
        /// <param name="declaration">Строка объявления поля из описания черты</param>
        /// <param name="value">Начальное значение ×100</param>
        internal TraitField(FieldDeclaration declaration, long value)
        {
            Declaration = declaration;
            Field = new ImpactField(value);
        }

        /// <summary>Строка объявления поля</summary>
        internal FieldDeclaration Declaration { get; }

        /// <summary>Ключ объявления</summary>
        internal string Key => Declaration.Key;

        /// <summary>Управляемое поле ImpactWave — один экземпляр на всё время жизни черты</summary>
        internal ImpactField Field { get; }
    }
}
