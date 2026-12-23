using Vortex.Core.ImpactWaveSystem.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Model.Runtime;

namespace Vortex.Core.ImpactWaveSystem.Controllers
{
    /// <summary>
    /// Область чтения: пока она открыта, поля и счётчики читаются по её виду расчёта — обычные значения или слоты
    /// превью. <see cref="Dispose"/> возвращает вид, который был до неё.
    /// </summary>
    /// <remarks>
    /// Держать только через <c>using</c> и только вокруг синхронного кода: тип нельзя сохранить в поле и пронести через
    /// <c>await</c> — это запрещает компилятор. Области закрываются в порядке, обратном открытию.
    /// </remarks>
    public readonly ref struct CalculationScope
    {
        private readonly CalculationKind _previous;

        /// <summary>Область открыта конструктором; значение по умолчанию ничего не закрывает.</summary>
        private readonly bool _isOpened;

        internal CalculationScope(CalculationKind kind)
        {
            _previous = ImpactWaveState.ReadKind;
            _isOpened = true;
            ImpactWaveState.ReadKind = kind;
        }

        /// <summary>Закрывает область: чтение возвращается к виду, который был до открытия.</summary>
        public void Dispose()
        {
            if (_isOpened)
                ImpactWaveState.ReadKind = _previous;
        }
    }
}
