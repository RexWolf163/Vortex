namespace Vortex.Core.ImpactWaveSystem.Config
{
    /// <summary>
    /// Снимок трёх лимитов цепочки, который драйвер передаёт ядру на старте; в рантайме не меняется.
    /// Значение по умолчанию — все контроли выключены: ядро обязано получить снимок от драйвера до первого корня.
    /// </summary>
    public readonly struct ImpactLimits
    {
        /// <summary>Глубина цепочки — сколько дочерних кадров вложено от корневого.</summary>
        public ImpactLimit Depth { get; }

        /// <summary>Ширина — сколько запросов на новые кадры исполняет один кадр.</summary>
        public ImpactLimit Width { get; }

        /// <summary>Общее число кадров одного корня.</summary>
        public ImpactLimit FramesPerRoot { get; }

        /// <summary>Создаёт снимок лимитов.</summary>
        /// <param name="depth">Лимит глубины цепочки.</param>
        /// <param name="width">Лимит запросов одного кадра.</param>
        /// <param name="framesPerRoot">Лимит числа кадров корня.</param>
        public ImpactLimits(ImpactLimit depth, ImpactLimit width, ImpactLimit framesPerRoot)
        {
            Depth = depth;
            Width = width;
            FramesPerRoot = framesPerRoot;
        }
    }
}
