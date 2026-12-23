namespace Vortex.Core.SettingsSystem.Model
{
    public partial class SettingsModel
    {
        /// <summary>Число автосейвов ограничено (<c>SaveSettings</c>); <c>false</c> — старые не удаляются.</summary>
        public bool LimitAutoSaves { get; private set; } = true;

        /// <summary>Сколько автосейвов хранить при включённом ограничении (<c>SaveSettings</c>), не меньше 1.</summary>
        public int AutoSavesCount { get; private set; } = 3;
    }
}
