namespace Vortex.Core.ImpactWaveSystem.Config
{
    /// <summary>
    /// Один лимит цепочки: предельное значение и признак «контроль включён».
    /// При выключенном контроле значение не проверяется.
    /// </summary>
    public readonly struct ImpactLimit
    {
        /// <summary>Предельное значение.</summary>
        public int Value { get; }

        /// <summary>Включён ли контроль этого лимита.</summary>
        public bool IsEnabled { get; }

        /// <summary>Создаёт лимит.</summary>
        /// <param name="value">Предельное значение.</param>
        /// <param name="isEnabled">Включён ли контроль.</param>
        public ImpactLimit(int value, bool isEnabled)
        {
            Value = value;
            IsEnabled = isEnabled;
        }
    }
}
